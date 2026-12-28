using LetsShop.Services.Catalog.Models.Names.DTOs;
using LetsShop.Services.Catalog.Services.Names;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The types of products, for the filter of the products.</summary>
[ApiController]
[Route("api/product-types")]
[AllowAnonymous]
public class ProductTypesController(IProductTypeService types) : ControllerBase
{
    /// <summary>All types by name.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CatalogNameDTO>> List(CancellationToken cancelToken) => types.ListForShopAsync(cancelToken);
}
