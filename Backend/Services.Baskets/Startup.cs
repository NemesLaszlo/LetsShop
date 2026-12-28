using LetsShop.Services.Catalog;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Baskets;

public static class Startup
{
    /// <summary>Registers the baskets of customers and visitors. Needs the catalog.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddBaskets<TDb>(this IServiceCollection services) where TDb : IBasketDbContext, ICatalogDbContext =>
        services.AddScoped<IBasketDbContext>(s => s.GetRequiredService<TDb>());
}
