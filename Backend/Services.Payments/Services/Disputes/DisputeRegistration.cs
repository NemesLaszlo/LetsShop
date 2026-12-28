using LetsShop.Common.Services.Payments;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Payments.Services.Disputes;

internal static class DisputeRegistration
{
    /// <summary>Registers the disputes.</summary>
    public static IServiceCollection AddDisputes(this IServiceCollection services) => services.AddScoped<IOrderDisputeService, OrderDisputeService>();
}
