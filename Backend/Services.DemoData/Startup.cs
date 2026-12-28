using LetsShop.Services.Baskets;
using LetsShop.Services.Catalog;
using LetsShop.Services.Orders;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.DemoData;

public static class StartupExtensions
{
    /// <summary>Registers what fills a shop with invented products, a customer and orders.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddDemoData<TDb>(this IServiceCollection services)
        where TDb : ICatalogDbContext, IBasketDbContext, IOrdersDbContext => services;
}
