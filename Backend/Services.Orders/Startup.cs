using LetsShop.Services.Baskets;
using LetsShop.Services.Catalog;
using LetsShop.Services.Orders.Services.Orders;
using LetsShop.Services.Orders.Services.OwnData;
using LetsShop.Services.Orders.Services.Preparation;
using LetsShop.Services.Orders.Services.Reorder;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Orders;

public static class Startup
{
    /// <summary>Registers addresses, delivery methods, the checkout and the orders. Needs the baskets, and payments to cancel an order.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddOrders<TDb>(this IServiceCollection services)
        where TDb : IOrdersDbContext, IBasketDbContext, ICatalogDbContext =>
        services.AddScoped<IOrdersDbContext>(s => s.GetRequiredService<TDb>())
            .AddScoped<OrderPreparationService>()
            .AddOrderServices()
            .AddOwnData()
            .AddReorder();

    /// <summary>Makes the counters that are missing, and checks the currency. After the migration, and before the first request.</summary>
    /// <exception cref="InvalidOperationException">The settings name another currency than that of the orders.</exception>
    public static async Task InitializeOrdersAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OrderPreparationService>().PrepareAsync();
    }
}
