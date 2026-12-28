using Cloud.File.Storage.Manager.Common;
using LetsShop.Services.FileStorage.Models;
using Microsoft.Extensions.Logging;

namespace LetsShop.Services.FileStorage.Services;

/// <summary>A folder. Asking for a missing file succeeds in a missing folder too, so its check looks at the folder.</summary>
internal sealed class FolderFileStore(ICloudFileStorageManager files, string root, ILogger<FileStore> log, TimeProvider time)
    : FileStore(files, log, time)
{
    // Without the folder, every file would seem to be deleted, and a new one would go to the disk of this server and not to the share.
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

    // For example a network share that is not mounted.
    private DirectoryNotFoundException? findProblem() =>
        Directory.Exists(root) ? null : new DirectoryNotFoundException($"The folder for the files does not exist: {root}");
}
