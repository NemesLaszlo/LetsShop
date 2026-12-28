using LetsShop.Common;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The brands, for the filter of the products.</summary>
[ApiController]
[Route("api/brands")]
[AllowAnonymous]
public class BrandsController : ControllerBase
{
    /// <summary>All brands by name.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CatalogNameDTO>> List(CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
