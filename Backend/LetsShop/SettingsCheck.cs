using CommonLibraries.AspNetCore.Cors.Settings;
using CommonLibraries.AspNetCore.SecurityHeaders;
using CommonLibraries.Core.Helpers;
using LetsShop.Common;
using LetsShop.Common.Settings;

namespace LetsShop;

/// <summary>Finds settings that contradict each other or have the wrong form, before anything uses them.</summary>
internal static class SettingsCheck
{
    /// <summary>The caches that the application allows. A database would be slower than what it caches.</summary>
    private enum CacheChoice
    {
        InMemory,
        Redis
    }

    // The one in which Docker shows the shop with invented products.
    private const string DemoEnvironment = "Demo";

    /// <param name="configuration">The settings.</param>
    /// <param name="environment">The name of the environment, such as <c>Production</c>.</param>
    /// <returns>One sentence for each problem, without secrets.</returns>
    public static IReadOnlyList<string> FindProblems(IConfiguration configuration, string environment) =>
    [
        .. checkHttp(configuration),
        .. Database.Startup.CheckDatabaseSettings(configuration),
        .. checkCache(configuration),
        .. Services.FileStorage.Startup.CheckFileStorageSettings(configuration),
        .. Services.Email.Startup.CheckEmailSettings(configuration, environment),
        .. Common.Startup.CheckShopSettings(configuration),
        .. Services.Payments.Startup.CheckPaymentSettings(configuration),
        .. checkDemo(configuration, environment)
    ];

    private static List<string> checkHttp(IConfiguration configuration)
    {
        var problems = new List<string>();
        configuration.ReadSection<SecurityHeadersSettings>("SecurityHeaders", problems);
        var settings = configuration.ReadSection<HttpSettings>("HttpSettings", problems);
        foreach (var url in settings.Urls)
            // "+" and "*" stand for all addresses of the computer, and are no host names.
            if (!Uri.TryCreate(url.Replace("//+", "//any").Replace("//*", "//any"), UriKind.Absolute, out var parsed)
                || parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
                problems.Add($"HttpSettings:Urls has \"{url}\", but an address looks like http://localhost:8080.");
        if (!string.IsNullOrWhiteSpace(settings.PublicUrl) && !isPublicUrl(settings.PublicUrl))
            problems.Add($"HttpSettings:PublicUrl is \"{settings.PublicUrl}\", but it has to be an address such as https://letsshop.example.com.");
        return problems;
    }

    private static List<string> checkCache(IConfiguration configuration)
    {
        var problems = new List<string>();
        var type = configuration.ReadChoice<CacheChoice>("CacheSettings:Type", problems);
        const string redis = "CacheSettings:RedisCacheSettings:Configuration";
        const string size = "CacheSettings:InMemoryCacheSettings:MaxCacheSize";
        if (type == CacheChoice.Redis)
            problems.Require("CacheSettings:Type is \"Redis\"", (redis, configuration[redis]));
        else if (configuration[size] is { } text && !string.IsNullOrWhiteSpace(text) && !isSize(text))
            problems.Add($"{size} has to be a size with its unit, such as 500kb, 50mb or 1gb.");
        return problems;
    }

    // In a real shop, simulated payments would give the goods away, and the password of the demo customer is public.
    private static List<string> checkDemo(IConfiguration configuration, string environment)
    {
        var problems = new List<string>();
        var demoData = configuration.ReadSection<DemoDataSettings>(DemoDataSettings.Section, problems).Enabled;
        // The check of the shop has already named a wrong form.
        var demoPayment = configuration.ReadSection<ShopSettings>(ShopSettings.Section, []).DemoPayment;
        if (new[] { Environments.Development, DemoEnvironment }.Contains(environment, StringComparer.OrdinalIgnoreCase))
            return problems;
        var inUse = new[] { ("ShopSettings:DemoPayment", demoPayment), ("DemoData:Enabled", demoData) };
        foreach (var (setting, _) in inUse.Where(s => s.Item2))
            problems.Add($"{setting} is true, but the environment is \"{environment}\", and it is only for Development and Demo.");
        return problems;
    }

    // Paths are added to it, so nothing may stand behind its own path.
    private static bool isPublicUrl(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
        && url.Query.Length == 0 && url.Fragment.Length == 0 && url.UserInfo.Length == 0;

    private static bool isSize(string text)
    {
        try
        {
            SizeHelper.GetSize(text);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>The section that CommonLibraries reads.</summary>
    private sealed class HttpSettings
    {
        public string[] Urls { get; set; } = [];

        public string PublicUrl { get; set; } = "";

        public CorsHeaders Cors { get; set; } = new();
    }
}
