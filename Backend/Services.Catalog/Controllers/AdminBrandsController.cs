using LetsShop.Common.Authorization;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using LetsShop.Services.Catalog.Services.Names;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The brands, for administrators.</summary>
[ApiController]
[Route("api/admin/brands")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminBrandsController(IBrandService brands) : ControllerBase
{
    /// <summary>All brands by name.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CatalogNameDTO>> List(CancellationToken cancelToken) => brands.ListAsync(cancelToken);

    /// <summary>Adds a brand.</summary>
    [HttpPost]
    public Task<CatalogNameDTO> Create([FromBody] SaveCatalogNameDTO brand, CancellationToken cancelToken) =>
        brands.CreateAsync(brand.Name, cancelToken);

    /// <summary>Gives a brand another name.</summary>
    [HttpPut("{id:guid}")]
    public Task<CatalogNameDTO> Rename(Guid id, [FromBody] SaveCatalogNameDTO brand, CancellationToken cancelToken) =>
        brands.RenameAsync(id, brand.Name, cancelToken);

    /// <summary>Deletes a brand that no product uses.</summary>
    [HttpDelete("{id:guid}")]
    public Task Delete(Guid id, CancellationToken cancelToken) => brands.DeleteAsync(id, cancelToken);
}
