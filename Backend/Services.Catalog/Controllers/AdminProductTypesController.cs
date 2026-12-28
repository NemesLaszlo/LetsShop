using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The types of products, for administrators.</summary>
[ApiController]
[Route("api/admin/product-types")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminProductTypesController : ControllerBase
{
    /// <summary>All types by name.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CatalogNameDTO>> List(CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Adds a type.</summary>
    [HttpPost]
    public Task<CatalogNameDTO> Create([FromBody] SaveCatalogNameDTO type, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Gives a type another name.</summary>
    [HttpPut("{id:guid}")]
    public Task<CatalogNameDTO> Rename(Guid id, [FromBody] SaveCatalogNameDTO type, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Deletes a type that no product uses.</summary>
    [HttpDelete("{id:guid}")]
    public Task Delete(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
