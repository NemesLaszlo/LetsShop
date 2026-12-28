using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The products, for administrators.</summary>
[ApiController]
[Route("api/admin/products")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminProductsController : ControllerBase
{
    // A form has some lines around the file.
    private const int MaxUploadRequest = PictureLimits.MaxUploadBytes + 64 * 1024;

    /// <summary>One page of the products, also of those that are switched off.</summary>
    [HttpGet]
    public Task<PaginationDTO<AdminProductDTO>> Search([FromQuery] QueryAdminProductDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>One product.</summary>
    [HttpGet("{id:guid}")]
    public Task<AdminProductDTO> Get(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Adds a product.</summary>
    [HttpPost]
    public Task<AdminProductDTO> Create([FromBody] CreateProductDTO product, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Changes a product. Orders that exist keep the name and the price they have.</summary>
    [HttpPut("{id:guid}")]
    public Task<AdminProductDTO> Change(Guid id, [FromBody] ChangeProductDTO product, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Adds goods to the stock, or takes some away.</summary>
    [HttpPost("{id:guid}/stock")]
    public Task<AdminProductDTO> ChangeStock(Guid id, [FromBody] ChangeStockDTO stock, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Adds a picture: JPEG, PNG or WebP.</summary>
    [HttpPost("{id:guid}/pictures")]
    [RequestSizeLimit(MaxUploadRequest)]
    public Task<AdminProductDTO> AddPicture(Guid id, IFormFile picture, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Puts the pictures into another order.</summary>
    [HttpPut("{id:guid}/pictures/order")]
    public Task<AdminProductDTO> OrderPictures(Guid id, [FromBody] OrderPicturesDTO order, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();
}
