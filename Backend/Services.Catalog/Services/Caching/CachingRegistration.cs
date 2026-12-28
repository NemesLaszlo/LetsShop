using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Catalog.Services.Caching;

internal static class CachingRegistration
{
    /// <summary>Registers what keeps the catalog in the cache. One for the server, because it counts its warnings.</summary>
    public static IServiceCollection AddCatalogCaching(this IServiceCollection services) =>
        services.AddSingleton<ICatalogCacheService, CatalogCacheService>();
}
