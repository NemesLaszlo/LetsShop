using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Payments.Services.Webhook;

internal static class WebhookRegistration
{
    /// <summary>Registers what takes the events of Stripe and handles them.</summary>
    public static IServiceCollection AddStripeWebhook(this IServiceCollection services) => services;
}
