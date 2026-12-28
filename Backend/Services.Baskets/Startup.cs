using LetsShop.Common.Services.Maintenance;
using LetsShop.Services.Baskets.Services;
using LetsShop.Services.Catalog;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Baskets;

public static class Startup
{
    /// <summary>Registers the baskets of customers and visitors, and their clean-up. Needs the catalog.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddBaskets<TDb>(this IServiceCollection services) where TDb : IBasketDbContext, ICatalogDbContext
    {
        services.AddScoped<IBasketDbContext>(s => s.GetRequiredService<TDb>());
        services.AddScoped<IGuestKeyService, GuestKeyService>();
        services.AddScoped<IBasketMergeService, BasketMergeService>();
        services.AddScoped<IBasketService, BasketService>();
        services.AddScoped<ICleanUpService, BasketCleanUpService>();
        return services;
    }
}
