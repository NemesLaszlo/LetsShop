using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Payments.Services.Overview;

internal static class OverviewRegistration
{
    /// <summary>Registers what an administrator sees first.</summary>
    public static IServiceCollection AddOverview(this IServiceCollection services) => services;
}
