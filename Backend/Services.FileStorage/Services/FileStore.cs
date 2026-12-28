using System.Text.RegularExpressions;
using Cloud.File.Storage.Manager.Common;
using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Services.FileStorage.Models;
using Microsoft.Extensions.Logging;

namespace LetsShop.Services.FileStorage.Services;

/// <summary>Any of the stores of Cloud.File.Storage.Manager.</summary>
internal partial class FileStore(ICloudFileStorageManager files, ILogger<FileStore> log, TimeProvider time) : IFileStore
{
    private readonly LogLimit _warning = new(TimeSpan.FromMinutes(1), time);

    public Task<string> SaveAsync(string folder, Stream content, CancellationToken cancelToken) =>
        SaveAsync(folder, $"{Guid.CreateVersion7():N}", content, cancelToken);

    public virtual async Task<string> SaveAsync(string folder, string name, Stream content, CancellationToken cancelToken)
    {
        cancelToken.ThrowIfCancellationRequested();
        checkParts(folder, nameof(folder));
        if (!partPattern().IsMatch(name))
            throw new ArgumentException($"\"{name}\" is not a name for a file.", nameof(name));
        var key = $"{folder}/{name}";
        var source = new KeptOpenStream(content);
        try
        {
            await files.UpdateFileAsync(key, UpdateFileMode.Overwrite, source);
            return key;
        }
        catch (Exception ex)
        {
            await deleteRestAsync(key);
            if (source.HasFailed)
                throw;
            throw Unavailable(ex);
        }
    }

    public virtual async Task<StoredFile?> OpenAsync(string key, CancellationToken cancelToken)
    {
        cancelToken.ThrowIfCancellationRequested();
        return await askAsync(async () =>
        {
            var info = await files.GetFileInfoAsync(key);
            if (!info.Exists || info.IsDirectory)
                return null;
            try
            {
                return new StoredFile(await files.ReadFileAsync(key), info.Length);
            }
            catch (Exception)
            {
                // Deleted in between? Each store has its own exception for it.
                if ((await files.GetFileInfoAsync(key)).Exists)
                    throw;
                return null;
            }
        });
    }

    public virtual Task<bool> DeleteAsync(string key, CancellationToken cancelToken)
    {
        cancelToken.ThrowIfCancellationRequested();
        return askAsync(() => files.DeleteAsync(key));
    }

    public virtual Task<bool> DeleteFolderAsync(string folder, CancellationToken cancelToken)
    {
        cancelToken.ThrowIfCancellationRequested();
        checkParts(folder, nameof(folder));
        return askAsync(() => files.DeleteAsync(folder));
    }

    // The name does not matter: a store that cannot be reached, or refuses the login, throws.
    public virtual Task CheckAsync(CancellationToken cancelToken) => files.GetFileInfoAsync("health-check").WaitAsync(cancelToken);

    /// <summary>The error for the caller. The reason goes to the log, but not with every picture of every page.</summary>
    protected AppException Unavailable(Exception reason)
    {
        if (_warning.MayWrite())
            log.LogError(reason, "The file store does not answer, so pictures cannot be shown or added. Check the section FileStorage and the "
                + "store it names. This message comes at most once a minute");
        return Errors.FileStoreUnavailable();
    }

    // Each store has exceptions of its own. A key that no store takes is a mistake of the caller.
    private async Task<T> askAsync<T>(Func<Task<T>> ask)
    {
        try
        {
            return await ask();
        }
        catch (Exception ex) when (ex is not ArgumentException)
        {
            throw Unavailable(ex);
        }
    }

    // The stores drop empty parts, so "pictures/" with a missing id behind it would be all pictures.
    private static void checkParts(string folder, string parameter)
    {
        if (!folder.Split('/').All(part => partPattern().IsMatch(part)))
            throw new ArgumentException($"\"{folder}\" is not a folder for files.", parameter);
    }

    // What every store takes, and what cannot leave the folder.
    [GeneratedRegex(@"^[A-Za-z0-9_-]+(\.[A-Za-z0-9_-]+)*\z")]
    private static partial Regex partPattern();

    // Some stores keep the part that arrived before the error.
    private async Task deleteRestAsync(string key)
    {
        try
        {
            await files.DeleteAsync(key);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "The upload {Key} failed, and its rest could not be deleted. A part that nothing uses may stay in the file store. "
                + "Delete it there when the store answers again", key);
        }
    }
}
