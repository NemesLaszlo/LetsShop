using Cloud.File.Storage.Manager.Common;
using LetsShop.Services.FileStorage.Models;
using Microsoft.Extensions.Logging;

namespace LetsShop.Services.FileStorage.Services;

/// <summary>
/// A folder. While it is missing, for example because a network share is not mounted, the library acts as if it were empty. So every call
/// looks at the folder first.
/// </summary>
internal sealed class FolderFileStore(ICloudFileStorageManager files, string root, ILogger<FileStore> log, TimeProvider time)
    : FileStore(files, log, time)
{
    // The library would make the folder, and the file would be on the disk of this server and not on the share.
    public override Task<string> SaveAsync(string folder, string name, Stream content, CancellationToken cancelToken)
    {
        checkRoot();
        return base.SaveAsync(folder, name, content, cancelToken);
    }

    public override Task<StoredFile?> OpenAsync(string key, CancellationToken cancelToken)
    {
        checkRoot();
        return base.OpenAsync(key, cancelToken);
    }

    // "There was nothing" would be taken for "it is gone", and the file would come back with the share.
    public override Task<bool> DeleteAsync(string key, CancellationToken cancelToken)
    {
        checkRoot();
        return base.DeleteAsync(key, cancelToken);
    }

    public override Task<bool> DeleteFolderAsync(string folder, CancellationToken cancelToken)
    {
        checkRoot();
        return base.DeleteFolderAsync(folder, cancelToken);
    }

    public override Task CheckAsync(CancellationToken cancelToken) => Task.Run(() =>
    {
        if (findProblem() is { } problem)
            throw problem;
    }, cancelToken).WaitAsync(cancelToken);

    private void checkRoot()
    {
        if (findProblem() is { } problem)
            throw Unavailable(problem);
    }

    private DirectoryNotFoundException? findProblem() =>
        Directory.Exists(root) ? null : new DirectoryNotFoundException($"The folder for the files does not exist: {root}");
}
