using LetsShop.Services.Catalog.Services.Pictures;
using LetsShop.Services.FileStorage.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The pictures of the products. The pages write the addresses themselves, so they are not in the description of the API.</summary>
[ApiController]
[Route("api/pictures")]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class PicturesController(IPictureService pictures, IFileStore files) : ControllerBase
{
    /// <summary>A picture as WebP. Also of a product that is switched off, because administrators see it.</summary>
    /// <param name="id">The picture.</param>
    /// <param name="size">The width in pixels: 320, 800 or 1600.</param>
    /// <param name="cancelToken">Stops the download.</param>
    [HttpGet("{id:guid}/{size:int}")]
    public async Task<IActionResult> Get(Guid id, int size, CancellationToken cancelToken) =>
        await this.SendPublicFileAsync(files, await pictures.FindFileAsync(id, size, cancelToken), PictureSizes.ContentType, cancelToken);
}
