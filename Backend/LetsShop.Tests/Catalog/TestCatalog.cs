using System.Net.Http.Headers;
using LetsShop.Common.Authorization;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;

namespace LetsShop.Tests.Catalog;

/// <summary>Fills the catalog through the API, as an administrator does.</summary>
internal sealed class TestCatalog(TestApp server)
{
    public HttpClient Admin { get; } = TestLogin.SignIn(server.CreateClient(), Guid.NewGuid(), Permission.CatalogAdmin);

    public HttpClient Visitor { get; } = server.CreateClient();

    public Task<CatalogNameDTO> AddBrandAsync(string? name = null) =>
        Admin.CallAsync<CatalogNameDTO>(HttpMethod.Post, "/api/admin/brands", new { name = name ?? $"Brand {Guid.NewGuid():N}" });

    public Task<CatalogNameDTO> AddTypeAsync(string? name = null) =>
        Admin.CallAsync<CatalogNameDTO>(HttpMethod.Post, "/api/admin/product-types", new { name = name ?? $"Type {Guid.NewGuid():N}" });

    /// <summary>Without a brand or a type, the product gets one of its own.</summary>
    public async Task<AdminProductDTO> AddProductAsync(string name = "Warm Gloves", long price = 1099, int stock = 10, bool isActive = true,
        Guid? brandId = null, Guid? typeId = null) =>
        await Admin.CallAsync<AdminProductDTO>(HttpMethod.Post, "/api/admin/products",
            Input(name, price, stock, isActive, brandId ?? (await AddBrandAsync()).Id, typeId ?? (await AddTypeAsync()).Id));

    public static object Input(string name, long price, int stock, bool isActive, Guid brandId, Guid typeId) =>
        new { name, description = "They are warm.", price, stock, isActive, brandId, typeId };

    /// <summary>What the page of a product sends to change it.</summary>
    public static object InputOf(AdminProductDTO product, string? name = null, string? description = null, long? price = null, bool? isActive = null,
        Guid? brandId = null, Guid? typeId = null) => new
        {
            name = name ?? product.Name,
            description = description ?? product.Description,
            price = price ?? product.Price,
            isActive = isActive ?? product.IsActive,
            brandId = brandId ?? product.Brand.Id,
            typeId = typeId ?? product.Type.Id
        };

    /// <summary>A form with a file. The name and the type are what a browser claims, and nobody should believe them.</summary>
    public static MultipartFormDataContent Upload(byte[] file)
    {
        var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return new() { { content, "picture", "gloves.jpg" } };
    }

    public Task<AdminProductDTO> AddPictureAsync(Guid productId, byte[] file) =>
        Admin.CallAsync<AdminProductDTO>(HttpMethod.Post, $"/api/admin/products/{productId}/pictures", Upload(file));

    public Task<string> TryPictureAsync(Guid productId, byte[] file) =>
        Admin.TryAsync(HttpMethod.Post, $"/api/admin/products/{productId}/pictures", Upload(file));
}
