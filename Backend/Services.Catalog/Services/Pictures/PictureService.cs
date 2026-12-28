using System.Data;
using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Catalog.Services.Caching;
using LetsShop.Services.FileStorage.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>
/// A row names a folder in the file store. The files come before their row and go after it, so a server that dies in between leaves files
/// that nobody can ask for, and never a row without files.
/// </summary>
internal sealed class PictureService(ICatalogDbContext db, IFileStore files, IPictureProcessor processor, IShopAuditService audit,
    ICatalogCacheService cache, TimeProvider time, ILogger<PictureService> log) : IPictureService
{
    public async Task<string> FindFileAsync(Guid id, int width, CancellationToken cancelToken) =>
        PictureSizes.Widths.Contains(width)
        && await db.ProductPictures.Where(p => p.Id == id).Select(p => p.FileKey).SingleOrDefaultAsync(cancelToken) is { } folder
            ? $"{folder}/{PictureSizes.FileOf(width)}"
            : throw Errors.PictureNotFound();

    public async Task CheckRoomAsync(Guid productId, CancellationToken cancelToken)
    {
        var count = await db.Products.Where(p => p.Id == productId).Select(p => (int?)p.Pictures.Count).SingleOrDefaultAsync(cancelToken);
        if (count == null)
            throw Errors.ProductNotFound();
        if (count >= PictureLimits.MaxPictures)
            throw Errors.PictureLimitReached();
    }

    public async Task AddAsync(Guid productId, Stream content, CancellationToken cancelToken)
    {
        var processed = await processor.ProcessAsync(content, cancelToken);
        var id = Guid.CreateVersion7();
        var folder = $"pictures/{id:N}";
        try
        {
            foreach (var (name, file) in processed.Files)
                await files.SaveAsync(folder, name, new MemoryStream(file), cancelToken);
            await insertAsync(productId, position => new()
            {
                Id = id,
                ProductId = productId,
                Position = position,
                FileKey = folder,
                Width = processed.Width,
                Height = processed.Height
            }, cancelToken);
        }
        catch (Exception)
        {
            await deleteUnusedAsync(id, folder);
            throw;
        }
        await cache.ClearAsync();
    }

    public async Task OrderAsync(Guid productId, IReadOnlyList<Guid> pictureIds, CancellationToken cancelToken)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken))
        {
            var product = await holdProductAsync(productId, cancelToken);
            var pictures = await db.ProductPictures.Where(p => p.ProductId == productId).OrderBy(p => p.Position).ThenBy(p => p.Id)
                .ToArrayAsync(cancelToken);
            if (pictureIds.Count != pictures.Length || !pictures.Select(p => p.Id).ToHashSet().SetEquals(pictureIds))
                throw Errors.InvalidInput("The order has to name every picture of the product once.");
            if (pictures.Select(p => p.Id).SequenceEqual(pictureIds))
                return;
            foreach (var (index, id) in pictureIds.Index())
                pictures.Single(p => p.Id == id).Position = index + 1;
            audit.Add(AuditKind.PicturesOrdered, product);
            await db.SaveChangesAsync(cancelToken);
            await transaction.CommitAsync(cancelToken);
        }
        await cache.ClearAsync();
    }

    public async Task<Guid> DeleteAsync(Guid id, CancellationToken cancelToken)
    {
        var picture = await db.ProductPictures.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancelToken) ?? throw Errors.PictureNotFound();
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken))
        {
            var product = await holdProductAsync(picture.ProductId, cancelToken);
            if (await db.ProductPictures.Where(p => p.Id == id).ExecuteDeleteAsync(cancelToken) == 0)
                throw Errors.PictureNotFound(); // somebody else was faster
            audit.Add(AuditKind.PictureRemoved, product);
            await db.SaveChangesAsync(cancelToken);
            await transaction.CommitAsync(cancelToken);
        }
        await cache.ClearAsync();
        await deleteFilesAsync(picture.FileKey);
        return picture.ProductId;
    }

    private async Task insertAsync(Guid productId, Func<int, ProductPicture> create, CancellationToken cancelToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
        var product = await holdProductAsync(productId, cancelToken);
        // Again, because others may have added pictures since the check before the upload.
        var positions = await db.ProductPictures.Where(p => p.ProductId == productId).Select(p => p.Position).ToArrayAsync(cancelToken);
        if (positions.Length >= PictureLimits.MaxPictures)
            throw Errors.PictureLimitReached();
        db.ProductPictures.Add(create(positions.DefaultIfEmpty().Max() + 1));
        audit.Add(AuditKind.PictureAdded, product);
        await db.SaveChangesAsync(cancelToken);
        await transaction.CommitAsync(cancelToken);
    }

    /// <summary>
    /// Changes the row of the product, so that every other change of its pictures waits until this transaction ends. Two uploads at once
    /// would otherwise both see seven pictures and both add the eighth.
    /// </summary>
    /// <returns>The name of the product, for the audit.</returns>
    private async Task<string> holdProductAsync(Guid productId, CancellationToken cancelToken)
    {
        var (product, now) = (db.Products.Where(p => p.Id == productId), time.GetUtcNow().UtcDateTime);
        await product.ExecuteUpdateAsync(s => s.SetProperty(p => p.UpdatedAt, now), cancelToken);
        return await product.Select(p => p.Name).SingleOrDefaultAsync(cancelToken) ?? throw Errors.ProductNotFound();
    }

    // Looks first: when the connection breaks during the commit, nobody knows whether the row is there.
    private async Task deleteUnusedAsync(Guid id, string folder)
    {
        try
        {
            if (await db.ProductPictures.AnyAsync(p => p.Id == id, CancellationToken.None))
                return;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "An upload failed, and the database cannot say whether the picture {Id} exists. Its files stay in the folder {Folder} "
                + "of the file store. Delete the folder if the table ProductPictures does not have this id", id, folder);
            return;
        }
        await deleteFilesAsync(folder);
    }

    // Without the token of the request: nothing names the files any more, so nobody would come back for them.
    private async Task deleteFilesAsync(string folder)
    {
        try
        {
            await files.DeleteFolderAsync(folder, CancellationToken.None);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "The folder {Folder} could not be deleted from the file store. Nobody can see its pictures, they only take room. "
                + "Delete the folder there when the store answers again", folder);
        }
    }
}
