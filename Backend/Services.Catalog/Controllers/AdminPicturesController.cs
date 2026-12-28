using LetsShop.Common.Authorization;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.Catalog.Services.Pictures;
using LetsShop.Services.Catalog.Services.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Catalog.Controllers;

/// <summary>The pictures of the products, for administrators.</summary>
[ApiController]
[Route("api/admin/pictures")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminPicturesController(IPictureService pictures, IAdminProductService products) : ControllerBase
{
    /// <summary>Deletes a picture and answers with its product.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<AdminProductDTO> Delete(Guid id, CancellationToken cancelToken) =>
        await products.GetAsync(await pictures.DeleteAsync(id, cancelToken), cancelToken);
}
