using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The brands, for administrators.</summary>
[ApiController]
[Route("api/admin/brands")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminBrandsController : ControllerBase
{
    /// <summary>All brands by name.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CatalogNameDTO>> List(CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Adds a brand.</summary>
    [HttpPost]
    public Task<CatalogNameDTO> Create([FromBody] SaveCatalogNameDTO brand, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Gives a brand another name.</summary>
    [HttpPut("{id:guid}")]
    public Task<CatalogNameDTO> Rename(Guid id, [FromBody] SaveCatalogNameDTO brand, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Deletes a brand that no product uses.</summary>
    [HttpDelete("{id:guid}")]
    public Task Delete(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
