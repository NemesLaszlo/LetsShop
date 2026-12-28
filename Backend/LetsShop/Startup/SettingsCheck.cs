using CommonLibraries.AspNetCore.Cors.Settings;
using CommonLibraries.AspNetCore.SecurityHeaders;
using CommonLibraries.Core.Helpers;
using LetsShop.Common;
using LetsShop.Services.Payments.Settings;

namespace LetsShop.Startup;

/// <summary>Finds settings that contradict each other or have the wrong form, before anything uses them.</summary>
internal static class SettingsCheck
{
    /// <summary>The caches that the application allows. A database would be slower than what it caches.</summary>
    private enum CacheChoice
    {
        InMemory,
        Redis
    }

    /// <summary>Ends the start when a setting is wrong. The services would take a default for it, or fail without naming it.</summary>
    public static void ThrowIfWrong(IConfiguration configuration, IHostEnvironment environment)
    {
        var problems = FindProblems(configuration, environment.EnvironmentName);
        if (problems.Count > 0)
            throw new SettingsException(problems);
    }

    /// <param name="configuration">The settings.</param>
    /// <param name="environment">The name of the environment, such as <c>Production</c>.</param>
    /// <returns>One sentence for each problem, without secrets.</returns>
    public static IReadOnlyList<string> FindProblems(IConfiguration configuration, string environment) =>
    [
        .. checkHttp(configuration),
        .. Database.StartupExtensions.CheckDatabaseSettings(configuration),
        .. checkCache(configuration),
        .. Services.FileStorage.StartupExtensions.CheckFileStorageSettings(configuration),
        .. Services.Email.StartupExtensions.CheckEmailSettings(configuration, environment),
        .. Common.StartupExtensions.CheckFeatureSettings(configuration, environment),
        .. StripeSettingsCheck.FindProblems(configuration)
    ];

    private static List<string> checkHttp(IConfiguration configuration)
    {
        var problems = new List<string>();
        configuration.ReadSection<SecurityHeadersSettings>("SecurityHeaders", problems);
        configuration.ReadSection<SwaggerSettings>("Swagger", problems);
        problems.AddRange(checkSwitch(configuration, "UseDetailedExceptions"));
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

    // Paths are added to it, so nothing may stand behind its own path.
    private static bool isPublicUrl(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var url))
            return false;
        var isHttp = url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps;
        return isHttp && url.Query.Length == 0 && url.Fragment.Length == 0 && url.UserInfo.Length == 0;
    }

    private static IEnumerable<string> checkSwitch(IConfiguration configuration, string path)
    {
        var text = configuration[path];
        if (!string.IsNullOrEmpty(text) && !bool.TryParse(text, out _))
            yield return $"{path} has to be true or false.";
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

    private sealed class SwaggerSettings
    {
        public bool Enabled { get; set; }
    }
}
