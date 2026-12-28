using System.Data;
using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Catalog.Services.Caching;
using LetsShop.Services.FileStorage.Services;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>
/// A row names a folder in the file store. The files come before their row and go after it, so there is never a row without files. While
/// there are files without a row, a <see cref="PictureCleanUp"/> names them, whatever fails or dies in between.
/// </summary>
internal sealed class PictureService(ICatalogDbContext db, IFileStore files, IPictureProcessor processor, IShopAuditService audit,
    ICatalogCacheService cache, PictureCleanUpService cleanUps, TimeProvider time) : IPictureService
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
        db.PictureCleanUps.Add(new() { Id = id, Folder = folder, CreatedAt = time.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(cancelToken);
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
        var cleanUp = new PictureCleanUp { Id = id, Folder = picture.FileKey, CreatedAt = time.GetUtcNow().UtcDateTime };
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken))
        {
            var product = await holdProductAsync(picture.ProductId, cancelToken);
            if (await db.ProductPictures.Where(p => p.Id == id).ExecuteDeleteAsync(cancelToken) == 0)
                throw Errors.PictureNotFound(); // somebody else was faster
            db.PictureCleanUps.Add(cleanUp);
            audit.Add(AuditKind.PictureRemoved, product);
            await db.SaveChangesAsync(cancelToken);
            await transaction.CommitAsync(cancelToken);
        }
        await cache.ClearAsync();
        await cleanUps.TryDeleteAsync(cleanUp);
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
        var picture = create(positions.DefaultIfEmpty().Max() + 1);
        db.ProductPictures.Add(picture);
        // From this commit on the files are needed. Without the row the clean-up has deleted them, because the store took too long.
        if (await db.PictureCleanUps.Where(c => c.Id == picture.Id).ExecuteDeleteAsync(cancelToken) == 0)
            throw Errors.FileStoreUnavailable();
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
}
