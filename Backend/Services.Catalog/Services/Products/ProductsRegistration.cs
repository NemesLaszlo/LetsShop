using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Catalog.Services.Products;

internal static class ProductsRegistration
{
    /// <summary>Registers the products, for customers and for administrators.</summary>
    public static IServiceCollection AddProducts(this IServiceCollection services) =>
        services.AddScoped<IProductService, ProductService>().AddScoped<IAdminProductService, AdminProductService>();
}
