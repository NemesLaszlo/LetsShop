using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Payments.Services.Gateway;

internal static class GatewayRegistration
{
    /// <summary>Registers the only code that talks to Stripe.</summary>
    // The folder is not called Stripe: inside this project, that name would then mean the folder and no longer the library.
    public static IServiceCollection AddStripeGateway(this IServiceCollection services) => services;
}
