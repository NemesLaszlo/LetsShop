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
    private const string Section = "StripeSettings";
    private const string SecretKey = $"{Section}:{nameof(StripeSettings.SecretKey)}";
    private const string PublishableKey = $"{Section}:{nameof(StripeSettings.PublishableKey)}";
    private const string WebhookSecret = $"{Section}:{nameof(StripeSettings.WebhookSecret)}";
    private const string ApiUrl = $"{Section}:{nameof(StripeSettings.ApiUrl)}";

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

        return services.AddSingleton(configuration.ReadSection<StripeSettings>(Section, []))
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

    /// <summary>What is wrong with the settings, one sentence each. None of them shows a key.</summary>
    public static IEnumerable<string> CheckPaymentSettings(IConfiguration configuration)
    {
        var problems = new List<string>();
        var settings = configuration.ReadSection<StripeSettings>(Section, problems);
        checkForm(SecretKey, settings.SecretKey, StripeKeys.Secret);
        checkForm(PublishableKey, settings.PublishableKey, StripeKeys.Publishable);
        checkForm(WebhookSecret, settings.WebhookSecret, StripeKeys.Webhook);
        if (settings.ApiUrl.Length > 0 && !(Uri.TryCreate(settings.ApiUrl, UriKind.Absolute, out var url)
            && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)))
            problems.Add($"{ApiUrl} has to be an address such as http://localhost:12111.");
        // With a key of another form, everything below would only repeat that.
        if (problems.Count > 0)
            return problems;

        var isLive = StripeKeys.IsLive(settings.SecretKey);
        if (settings.SecretKey.Length == 0 && settings.PublishableKey.Length == 0)
        {
            // Somebody meant to set up payments. Without this sentence the shop would run and nobody could pay.
            if (settings.WebhookSecret.Length > 0)
                problems.Add($"{WebhookSecret} is set, but {SecretKey} and {PublishableKey} are empty.");
        }
        else if (settings.SecretKey.Length == 0)
            problems.Add($"{PublishableKey} is set, but {SecretKey} is empty.");
        else if (settings.PublishableKey.Length == 0)
            problems.Add($"{SecretKey} is set, but {PublishableKey} is empty.");
        else if (isLive != StripeKeys.IsLive(settings.PublishableKey))
            problems.Add($"{SecretKey} is a {nameOf(isLive)} key, but {PublishableKey} is a {nameOf(!isLive)} key. "
                + "Both have to be of the same mode.");
        // With real money, the shop must not depend on the browser of the customer coming back.
        if (isLive && settings.WebhookSecret.Length == 0)
            problems.Add($"{SecretKey} is a live key, but {WebhookSecret} is empty.");
        // The key would go to a program that is not Stripe.
        if (isLive && settings.ApiUrl.Length > 0)
            problems.Add($"{SecretKey} is a live key, but {ApiUrl} is set, which is only for tests.");
        return problems;

        // Also for keys with a line break at the end, which a secret made from a file often has. Stripe would refuse each request.
        void checkForm(string setting, string key, string[] beginnings)
        {
            if (key.Length > 0 && !StripeKeys.HasForm(key, beginnings))
                problems.Add($"{setting} has to begin with {string.Join(" or ", beginnings)} and must not contain spaces or line breaks.");
        }
    }

    /// <summary>Writes into the log how the shop takes payments, and what is unusual about it.</summary>
    public static void LogPaymentMode(this IServiceProvider services, ILogger log)
    {
        var payments = services.GetRequiredService<IPaymentModeService>();
        log.LogInformation("Payments: {PaymentMode}",
            payments.Mode == PaymentMode.Stripe ? $"Stripe with {nameOf(payments.IsLive)} keys" : payments.Mode);
        if (payments.Mode != PaymentMode.Stripe)
            return;
        if (services.GetRequiredService<IOptionsMonitor<ShopSettings>>().CurrentValue.DemoPayment)
            log.LogWarning("ShopSettings:DemoPayment is ignored, because there are keys of Stripe. Customers pay through Stripe. Set it to "
                + "false, or remove the keys to try the shop without Stripe");
        if (services.GetRequiredService<StripeSettings>().WebhookSecret.Length == 0)
            log.LogWarning("{Setting} is empty, so Stripe cannot tell the shop about payments. An order can stay unpaid for some minutes when "
                + "the customer closes the page after paying. Create a webhook in the Stripe Dashboard and set its signing secret", WebhookSecret);
    }

    private static string nameOf(bool isLive) => isLive ? "live" : "test";
}
