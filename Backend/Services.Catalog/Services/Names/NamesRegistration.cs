using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Catalog.Services.Names;

internal static class NamesRegistration
{
    /// <summary>Registers the brands and the types of products.</summary>
    public static IServiceCollection AddCatalogNames(this IServiceCollection services) =>
        services.AddScoped<IBrandService, BrandService>().AddScoped<IProductTypeService, ProductTypeService>();
}
