using LetsShop.Common;
using Microsoft.Extensions.Configuration;

namespace LetsShop.Services.Payments.Settings;

/// <summary>Finds what is wrong with the keys of Stripe. No sentence shows a key.</summary>
public static class StripeSettingsCheck
{
    private const string SecretKey = $"{StripeSettings.Section}:{nameof(StripeSettings.SecretKey)}";
    private const string PublishableKey = $"{StripeSettings.Section}:{nameof(StripeSettings.PublishableKey)}";
    private const string WebhookSecret = $"{StripeSettings.Section}:{nameof(StripeSettings.WebhookSecret)}";
    private const string ApiUrl = $"{StripeSettings.Section}:{nameof(StripeSettings.ApiUrl)}";

    /// <returns>One sentence for each problem.</returns>
    public static IReadOnlyList<string> FindProblems(IConfiguration configuration)
    {
        var problems = new List<string>();
        var settings = configuration.ReadSection<StripeSettings>(StripeSettings.Section, problems);
        checkForms(settings, problems);
        // With a key of another form, the checks of the keys would only repeat that.
        if (problems.Count > 0)
            return problems;

        checkPair(settings, problems);
        if (StripeKeys.IsLive(settings.SecretKey))
            checkLive(settings, problems);
        return problems;
    }

    private static void checkForms(StripeSettings settings, List<string> problems)
    {
        checkForm(SecretKey, settings.SecretKey, StripeKeys.Secret, problems);
        checkForm(PublishableKey, settings.PublishableKey, StripeKeys.Publishable, problems);
        checkForm(WebhookSecret, settings.WebhookSecret, StripeKeys.Webhook, problems);
        if (settings.ApiUrl.Length > 0 && !isHttp(settings.ApiUrl))
            problems.Add($"{ApiUrl} has to be an address such as http://localhost:12111.");
    }

    // Also for keys with a line break at the end, which a secret made from a file often has. Stripe would refuse each request.
    private static void checkForm(string setting, string key, string[] beginnings, List<string> problems)
    {
        if (key.Length > 0 && !StripeKeys.HasForm(key, beginnings))
            problems.Add($"{setting} has to begin with {string.Join(" or ", beginnings)} and must not contain spaces or line breaks.");
    }

    private static bool isHttp(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps);

    /// <summary>The two keys belong together: both or none, and of the same mode.</summary>
    private static void checkPair(StripeSettings settings, List<string> problems)
    {
        var hasSecretKey = settings.SecretKey.Length > 0;
        var hasPublishableKey = settings.PublishableKey.Length > 0;
        if (!hasSecretKey && !hasPublishableKey)
        {
            // Somebody meant to set up payments. Without this sentence the shop would run and nobody could pay.
            if (settings.WebhookSecret.Length > 0)
                problems.Add($"{WebhookSecret} is set, but {SecretKey} and {PublishableKey} are empty.");
            return;
        }
        if (!hasSecretKey)
        {
            problems.Add($"{PublishableKey} is set, but {SecretKey} is empty.");
            return;
        }
        if (!hasPublishableKey)
        {
            problems.Add($"{SecretKey} is set, but {PublishableKey} is empty.");
            return;
        }

        var isLive = StripeKeys.IsLive(settings.SecretKey);
        if (isLive != StripeKeys.IsLive(settings.PublishableKey))
            problems.Add($"{SecretKey} is a {StripeKeys.ModeOf(isLive)} key, but {PublishableKey} is a {StripeKeys.ModeOf(!isLive)} key. "
                + "Both have to be of the same mode.");
    }

    private static void checkLive(StripeSettings settings, List<string> problems)
    {
        // With real money, the shop must not depend on the browser of the customer coming back.
        if (settings.WebhookSecret.Length == 0)
            problems.Add($"{SecretKey} is a live key, but {WebhookSecret} is empty.");
        // The key would go to a program that is not Stripe.
        if (settings.ApiUrl.Length > 0)
            problems.Add($"{SecretKey} is a live key, but {ApiUrl} is set, which is only for tests.");
    }
}
