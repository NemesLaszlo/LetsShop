using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Services.Orders;
using LetsShop.Services.Payments.Jobs;
using LetsShop.Services.Payments.Services.Demo;
using LetsShop.Services.Payments.Services.Disputes;
using LetsShop.Services.Payments.Services.Flow;
using LetsShop.Services.Payments.Services.Gateway;
using LetsShop.Services.Payments.Services.Mode;
using LetsShop.Services.Payments.Services.Overview;
using LetsShop.Services.Payments.Services.Refunds;
using LetsShop.Services.Payments.Services.Webhook;
using LetsShop.Services.Payments.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Payments;

public static class Startup
{
    /// <summary>
    /// Registers payments with the section <c>StripeSettings</c>: Stripe, the simulated payment, refunds, disputes and the overview. Needs
    /// the section <c>ShopSettings</c> and the orders.
    /// </summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddPayments<TDb>(this IServiceCollection services, IConfiguration configuration)
        where TDb : IPaymentsDbContext, IOrdersDbContext
    {
        // Finds what neither the browser nor an event of Stripe told the shop.
        services.Common().AddHostedJob<PaymentUpkeepJob, PaymentUpkeepJobSettings>();

        return services.AddSingleton(configuration.ReadSection<StripeSettings>(StripeSettings.Section, []))
            .AddSingleton<IPaymentModeService, PaymentModeService>()
            .AddScoped<IPaymentsDbContext>(s => s.GetRequiredService<TDb>())
            .AddStripeGateway()
            .AddPaymentFlow()
            .AddDemoPayment()
            .AddStripeWebhook()
            .AddRefunds()
            .AddDisputes()
            .AddOverview();
    }

    /// <summary>Writes into the log how the shop takes payments, and what is unusual about it.</summary>
    public static void LogPaymentMode(this IServiceProvider services, ILogger log)
    {
        var payments = services.GetRequiredService<IPaymentModeService>();
        log.LogInformation("Payments: {PaymentMode}",
            payments.Mode == PaymentMode.Stripe ? $"Stripe with {StripeKeys.ModeOf(payments.IsLive)} keys" : payments.Mode);
        if (payments.Mode != PaymentMode.Stripe)
            return;
        if (services.GetRequiredService<IOptionsMonitor<ShopSettings>>().CurrentValue.DemoPayment)
            log.LogWarning("ShopSettings:DemoPayment is ignored, because there are keys of Stripe. Customers pay through Stripe. Set it to "
                + "false, or remove the keys to try the shop without Stripe");
        if (services.GetRequiredService<StripeSettings>().WebhookSecret.Length == 0)
            log.LogWarning("{Setting} is empty, so Stripe cannot tell the shop about payments. An order can stay unpaid for some minutes when "
                + "the customer closes the page after paying. Create a webhook in the Stripe Dashboard and set its signing secret",
                $"{StripeSettings.Section}:{nameof(StripeSettings.WebhookSecret)}");
    }
}
