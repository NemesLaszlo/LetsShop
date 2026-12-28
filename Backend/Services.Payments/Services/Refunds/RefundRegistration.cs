using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Payments.Services.Refunds;

internal static class RefundRegistration
{
    /// <summary>Registers paying money back.</summary>
    public static IServiceCollection AddRefunds(this IServiceCollection services) => services;
}
