using CommonLibraries;
using LetsShop.Common;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The products as customers see them.</summary>
[ApiController]
[Route("api/products")]
[AllowAnonymous]
public class ProductsController : ControllerBase
{
    /// <summary>One page of the products that are for sale.</summary>
    [HttpGet]
    public Task<PaginationDTO<ProductListItemDTO>> Search([FromQuery] QueryProductDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>One product. Not found also when it is switched off.</summary>
    [HttpGet("{id:guid}")]
    public Task<ProductDTO> Get(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
