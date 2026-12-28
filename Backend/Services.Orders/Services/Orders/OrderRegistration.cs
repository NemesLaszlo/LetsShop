using LetsShop.Services.Orders.Services.Addresses;
using LetsShop.Services.Orders.Services.Checkout;
using LetsShop.Services.Orders.Services.DeliveryMethods;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Orders.Services.Orders;

internal static class OrderRegistration
{
    /// <summary>Registers the checkout, the pages of the orders, addresses and delivery methods.</summary>
    public static IServiceCollection AddOrderServices(this IServiceCollection services) =>
        services.AddScoped<IDeliveryMethodService, DeliveryMethodService>()
            .AddScoped<IAddressService, AddressService>()
            .AddScoped<OrderPlacementService>()
            .AddScoped<ICheckoutService, CheckoutService>()
            .AddSingleton<OrderRules>()
            .AddScoped<IOrderService, OrderService>()
            .AddScoped<IAdminOrderService, AdminOrderService>();
}
