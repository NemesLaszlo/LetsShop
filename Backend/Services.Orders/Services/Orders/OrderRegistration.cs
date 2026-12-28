using LetsShop.Common.Services.Orders;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Orders.Services.Orders;

internal static class OrderRegistration
{
    /// <summary>Registers the checkout, the orders with their states and history, addresses and delivery methods.</summary>
    public static IServiceCollection AddOrderServices(this IServiceCollection services) =>
        services.AddScoped<IOrderAttentionService, OrderAttentionService>();
}
