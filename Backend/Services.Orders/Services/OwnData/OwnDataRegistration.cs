using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Orders.Services.OwnData;

internal static class OwnDataRegistration
{
    /// <summary>Registers the download of what the shop knows about a customer.</summary>
    public static IServiceCollection AddOwnData(this IServiceCollection services) => services;
}
