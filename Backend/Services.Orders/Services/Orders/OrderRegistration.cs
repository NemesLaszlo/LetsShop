using LetsShop.Common.Services.Orders;
using LetsShop.Services.Orders.Services.Addresses;
using LetsShop.Services.Orders.Services.Checkout;
using LetsShop.Services.Orders.Services.DeliveryMethods;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Orders.Services.Orders;

internal static class OrderRegistration
{
    /// <summary>Registers the checkout, the orders with their states and history, addresses and delivery methods.</summary>
    public static IServiceCollection AddOrderServices(this IServiceCollection services) =>
        services.AddScoped<IDeliveryMethodService, DeliveryMethodService>()
            .AddScoped<IAddressService, AddressService>()
            .AddScoped<OrderPlacementService>()
            .AddScoped<ICheckoutService, CheckoutService>()
            .AddScoped<IOrderService, OrderService>()
            .AddScoped<IOrderAttentionService, OrderAttentionService>();
}
