using System.Globalization;
using LetsShop.Common;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Services.Pictures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>
/// Refuses an upload before its body is read, when the product has no room for it or when it is too large. An action gets its file only after
/// all of it has arrived.
/// </summary>
internal sealed class PictureUploadFilter(IPictureService pictures) : IAsyncResourceFilter
{
    /// <summary>The largest request. A form has some lines around the file.</summary>
    public const int MaxRequestBytes = PictureLimits.MaxUploadBytes + 64 * 1024;

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var (request, cancelToken) = (context.HttpContext.Request, context.HttpContext.RequestAborted);
        await pictures.CheckRoomAsync(Guid.Parse((string)context.RouteData.Values["id"]!, CultureInfo.InvariantCulture), cancelToken);
        // Here and not with [RequestSizeLimit]: after that one, the server closes the connection while the browser still sends, and the person
        // reads that the network is broken and not that the file is too large.
        if (request.ContentLength > MaxRequestBytes)
            throw Errors.PictureTooLarge();
        // A request that does not say how large it is can only be cut off.
        if (request.ContentLength == null && context.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
            limit.MaxRequestBodySize = MaxRequestBytes;
        if (request.HasFormContentType)
            try
            {
                // MVC would do this next, but it turns every problem into the same "invalid input". It takes the form from here.
                await request.ReadFormAsync(cancelToken);
            }
            catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
            {
                throw Errors.PictureTooLarge();
            }
            catch (InvalidDataException)
            {
                throw Errors.InvalidInput("The form cannot be read.");
            }
        await next();
    }
}
