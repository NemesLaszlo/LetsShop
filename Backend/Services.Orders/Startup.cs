using LetsShop.Common.Services.Orders;
using LetsShop.Services.Baskets;
using LetsShop.Services.Catalog;
using LetsShop.Services.Orders.Services.History;
using LetsShop.Services.Orders.Services.Orders;
using LetsShop.Services.Orders.Services.OwnData;
using LetsShop.Services.Orders.Services.Preparation;
using LetsShop.Services.Orders.Services.Reorder;
using LetsShop.Services.Orders.Services.States;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Orders;

public static class Startup
{
    /// <summary>Registers addresses, delivery methods, the checkout and the orders. Needs the baskets, and payments to cancel an order.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddOrders<TDb>(this IServiceCollection services)
        where TDb : IOrdersDbContext, IBasketDbContext, ICatalogDbContext
    {
        services.AddScoped<IOrdersDbContext>(s => s.GetRequiredService<TDb>());
        services.AddScoped<OrderPreparationService>();
        services.AddOrderServices();
        services.AddOwnData();
        services.AddReorder();

        // What changes the state of an order, and who calls it: people, and the end of the time to pay.
        services.AddScoped<IOrderStateService, OrderStateService>();
        services.AddScoped<IOrderCancelService, OrderCancelService>();
        services.AddScoped<IExpiredOrderService, ExpiredOrderService>();

        // What needs attention, and the notes that clear it.
        services.AddScoped<IOrderAttentionService, OrderAttentionService>();
        services.AddScoped<IOrderNoteService, OrderNoteService>();
        return services;
    }

    /// <summary>Makes the counters that are missing, and checks the currency. After the migration, and before the first request.</summary>
    /// <exception cref="InvalidOperationException">The settings name another currency than that of the orders.</exception>
    public static async Task InitializeOrdersAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OrderPreparationService>().PrepareAsync();
    }
}
