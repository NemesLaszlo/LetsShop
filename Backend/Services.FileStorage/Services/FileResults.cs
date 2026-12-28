using System.Security.Cryptography;
using System.Text;
using LetsShop.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace LetsShop.Services.FileStorage.Services;

public static class FileResults
{
    /// <summary>
    /// Sends a stored file through the application, whatever store it is in. Check first that the caller may see it. The browser
    /// keeps the file but asks again each time, so that check runs for every view and a file is gone as soon as it should be.
    /// </summary>
    /// <param name="controller">The controller that answers.</param>
    /// <param name="files">The store.</param>
    /// <param name="key">What <c>IFileStore.SaveAsync</c> returned.</param>
    /// <param name="contentType">The type that the application found out itself, never the one that the uploader named.</param>
    /// <param name="cancelToken">The end of the request.</param>
    public static Task<IActionResult> SendFileAsync(this ControllerBase controller, IFileStore files, string key, string contentType,
        CancellationToken cancelToken) => sendAsync(controller, files, key, contentType, "private, no-cache", cancelToken);

    /// <summary>
    /// The same for a file that everybody may see and whose address never gets another content. Browsers, and the servers between them and
    /// the application, keep it for a year without asking again, so it cannot be taken back from those that have it.
    /// </summary>
    public static Task<IActionResult> SendPublicFileAsync(this ControllerBase controller, IFileStore files, string key, string contentType,
        CancellationToken cancelToken) => sendAsync(controller, files, key, contentType, "public, max-age=31536000, immutable", cancelToken);

    private static async Task<IActionResult> sendAsync(ControllerBase controller, IFileStore files, string key, string contentType,
        string cacheControl, CancellationToken cancelToken)
    {
        // A file never changes, so its key also names its content. The hash hides how the files are ordered.
        var tag = new EntityTagHeaderValue($"\"{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)))}\"");
        var response = controller.Response;
        if (controller.Request.GetTypedHeaders().IfNoneMatch.Any(t => t.Compare(tag, useStrongComparison: false)))
        {
            response.Headers.CacheControl = cacheControl;
            response.GetTypedHeaders().ETag = tag;
            return controller.StatusCode(StatusCodes.Status304NotModified);
        }
        var file = await files.OpenAsync(key, cancelToken) ?? throw Errors.NotFound("There is no such file.");
        // Only now: nobody should keep an error for a year.
        response.Headers.CacheControl = cacheControl;
        if (!file.Content.CanSeek)
            response.ContentLength = file.Length;
        return new FileStreamResult(file.Content, contentType) { EntityTag = tag };
    }
}
