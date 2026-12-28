using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Payments.Services.Demo;

internal static class DemoPaymentRegistration
{
    /// <summary>Registers the simulated payment.</summary>
    public static IServiceCollection AddDemoPayment(this IServiceCollection services) => services;
}
