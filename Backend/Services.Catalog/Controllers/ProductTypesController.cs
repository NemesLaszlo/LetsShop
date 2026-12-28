using LetsShop.Common;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The types of products, for the filter of the products.</summary>
[ApiController]
[Route("api/product-types")]
[AllowAnonymous]
public class ProductTypesController : ControllerBase
{
    /// <summary>All types by name.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CatalogNameDTO>> List(CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
