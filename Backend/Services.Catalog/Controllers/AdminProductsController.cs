using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.Catalog.Services.Pictures;
using LetsShop.Services.Catalog.Services.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The products, for administrators.</summary>
[ApiController]
[Route("api/admin/products")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminProductsController(IAdminProductService products, IPictureService pictures) : ControllerBase
{
    /// <summary>One page of the products, also of those that are switched off.</summary>
    [HttpGet]
    public Task<PaginationDTO<AdminProductDTO>> Search([FromQuery] QueryAdminProductDTO query, CancellationToken cancelToken) =>
        products.SearchAsync(query, cancelToken);

    /// <summary>One product.</summary>
    [HttpGet("{id:guid}")]
    public Task<AdminProductDTO> Get(Guid id, CancellationToken cancelToken) => products.GetAsync(id, cancelToken);

    /// <summary>Adds a product.</summary>
    [HttpPost]
    public Task<AdminProductDTO> Create([FromBody] CreateProductDTO product, CancellationToken cancelToken) =>
        products.CreateAsync(product, cancelToken);

    /// <summary>Changes a product. Orders that exist keep the name and the price they have.</summary>
    [HttpPut("{id:guid}")]
    public Task<AdminProductDTO> Change(Guid id, [FromBody] ChangeProductDTO product, CancellationToken cancelToken) =>
        products.ChangeAsync(id, product, cancelToken);

    /// <summary>Adds goods to the stock, or takes some away.</summary>
    [HttpPost("{id:guid}/stock")]
    public Task<AdminProductDTO> ChangeStock(Guid id, [FromBody] ChangeStockDTO stock, CancellationToken cancelToken) =>
        products.ChangeStockAsync(id, stock, cancelToken);

    /// <summary>Adds a picture: JPEG, PNG or WebP.</summary>
    [HttpPost("{id:guid}/pictures")]
    [TypeFilter<PictureUploadFilter>]
    public async Task<AdminProductDTO> AddPicture(Guid id, IFormFile picture, CancellationToken cancelToken)
    {
        if (picture.Length > PictureLimits.MaxUploadBytes)
            throw Errors.PictureTooLarge();
        await using var content = picture.OpenReadStream();
        try
        {
            await pictures.AddAsync(id, content, cancelToken);
        }
        catch (AppException<ErrorCode> ex) when (ex.Error == ErrorCode.PictureBusy)
        {
            Response.Headers.RetryAfter = "5"; // seconds
            throw;
        }
        return await products.GetAsync(id, cancelToken);
    }

    /// <summary>Puts the pictures into another order.</summary>
    [HttpPut("{id:guid}/pictures/order")]
    public async Task<AdminProductDTO> OrderPictures(Guid id, [FromBody] OrderPicturesDTO order, CancellationToken cancelToken)
    {
        await pictures.OrderAsync(id, order.PictureIds, cancelToken);
        return await products.GetAsync(id, cancelToken);
    }
}
