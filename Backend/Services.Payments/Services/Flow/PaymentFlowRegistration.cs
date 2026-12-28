using LetsShop.Common.Services.Payments;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Payments.Services.Flow;

internal static class PaymentFlowRegistration
{
    /// <summary>Registers how an order gets paid, and how an unpaid one is closed.</summary>
    public static IServiceCollection AddPaymentFlow(this IServiceCollection services) =>
        services.AddScoped<IOrderPaymentService, OrderPaymentService>();
}
