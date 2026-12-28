using LetsShop.Common.Authorization;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using LetsShop.Services.Catalog.Services.Names;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The types of products, for administrators.</summary>
[ApiController]
[Route("api/admin/product-types")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminProductTypesController(IProductTypeService types) : ControllerBase
{
    /// <summary>All types by name.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CatalogNameDTO>> List(CancellationToken cancelToken) => types.ListAsync(cancelToken);

    /// <summary>Adds a type.</summary>
    [HttpPost]
    public Task<CatalogNameDTO> Create([FromBody] SaveCatalogNameDTO type, CancellationToken cancelToken) =>
        types.CreateAsync(type.Name, cancelToken);

    /// <summary>Gives a type another name.</summary>
    [HttpPut("{id:guid}")]
    public Task<CatalogNameDTO> Rename(Guid id, [FromBody] SaveCatalogNameDTO type, CancellationToken cancelToken) =>
        types.RenameAsync(id, type.Name, cancelToken);

    /// <summary>Deletes a type that no product uses.</summary>
    [HttpDelete("{id:guid}")]
    public Task Delete(Guid id, CancellationToken cancelToken) => types.DeleteAsync(id, cancelToken);
}
