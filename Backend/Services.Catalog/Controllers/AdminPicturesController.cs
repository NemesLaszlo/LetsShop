using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The pictures of the products, for administrators.</summary>
[ApiController]
[Route("api/admin/pictures")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminPicturesController : ControllerBase
{
    /// <summary>Deletes a picture and answers with its product.</summary>
    [HttpDelete("{id:guid}")]
    public Task<AdminProductDTO> Delete(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
