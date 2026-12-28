using LetsShop.Services.Catalog.Services.Caching;
using LetsShop.Services.Catalog.Services.Names;
using LetsShop.Services.Catalog.Services.Pictures;
using LetsShop.Services.Catalog.Services.Products;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Catalog;

public static class Startup
{
    /// <summary>Registers products, brands, types and pictures. Needs the cache and the file store.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddCatalog<TDb>(this IServiceCollection services) where TDb : ICatalogDbContext =>
        services.AddScoped<ICatalogDbContext>(s => s.GetRequiredService<TDb>())
            .AddCatalogCaching()
            .AddCatalogNames()
            .AddProducts()
            .AddPictures();
}
