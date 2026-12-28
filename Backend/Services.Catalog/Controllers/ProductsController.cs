using CommonLibraries;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.Catalog.Services.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The products as customers see them.</summary>
[ApiController]
[Route("api/products")]
[AllowAnonymous]
public class ProductsController(IProductService products) : ControllerBase
{
    /// <summary>One page of the products that are for sale.</summary>
    [HttpGet]
    public Task<PaginationDTO<ProductListItemDTO>> Search([FromQuery] QueryProductDTO query, CancellationToken cancelToken) =>
        products.SearchAsync(query, cancelToken);

    /// <summary>One product. Not found also when it is switched off.</summary>
    [HttpGet("{id:guid}")]
    public Task<ProductDTO> Get(Guid id, CancellationToken cancelToken) => products.GetAsync(id, cancelToken);
}
