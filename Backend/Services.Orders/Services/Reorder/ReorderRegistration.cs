using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Orders.Services.Reorder;

internal static class ReorderRegistration
{
    /// <summary>Registers "Order again".</summary>
    public static IServiceCollection AddReorder(this IServiceCollection services) => services;
}
