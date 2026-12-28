using LetsShop.Common.Services.Maintenance;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.FileStorage.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>Deletes the files of pictures that nobody needs any more.</summary>
internal sealed class PictureCleanUpService(ICatalogDbContext db, IFileStore files, TimeProvider time, ILogger<PictureCleanUpService> log) : ICleanUpService
{
    public string Name => "pictures";

    public async Task<int> CleanUpAsync(CancellationToken cancelToken)
    {
        var end = time.GetUtcNow().UtcDateTime - PictureCleanUp.KeptFor;
        var deleted = 0;
        foreach (var cleanUp in await db.PictureCleanUps.AsNoTracking().Where(c => c.CreatedAt <= end).ToArrayAsync(cancelToken))
        {
            cancelToken.ThrowIfCancellationRequested();
            if (await TryDeleteAsync(cleanUp))
                deleted++;
        }
        return deleted;
    }

    /// <summary>
    /// Deletes a folder, and then its row. It never fails and cannot be stopped: whoever removed the picture is done already, and what is
    /// left is for the next clean-up.
    /// </summary>
    public async Task<bool> TryDeleteAsync(PictureCleanUp cleanUp)
    {
        try
        {
            await files.DeleteFolderAsync(cleanUp.Folder, CancellationToken.None);
            // Another server can have done the same meanwhile, so it is no error when the row is gone.
            await db.PictureCleanUps.Where(c => c.Id == cleanUp.Id).ExecuteDeleteAsync(CancellationToken.None);
            return true;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "The folder {Folder} could not be deleted from the file store. Nobody can see its pictures. The clean-up tries again "
                + "every few hours. If this comes again, check the store in the section FileStorage", cleanUp.Folder);
            return false;
        }
    }
}
