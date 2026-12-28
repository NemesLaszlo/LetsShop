using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Common;

public static class StartupExtensions
{
    // "Demo" is the one in which Docker shows the shop with invented products.
    private static readonly string[] environmentsForTrying = ["Development", "Demo"];

    /// <summary>
    /// Registers the sections <c>ShopSettings</c> and <c>DemoData</c>. The features read them through <c>IOptionsMonitor</c>.
    /// </summary>
    public static IServiceCollection AddFeatureSettings(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<ShopSettings>(configuration.GetSection(ShopSettings.Section))
            .Configure<DemoDataSettings>(configuration.GetSection(DemoDataSettings.Section));

    /// <summary>What is wrong with the settings, one sentence each.</summary>
    /// <param name="configuration">The settings.</param>
    /// <param name="environment">The name of the environment, such as <c>Production</c>.</param>
    public static IEnumerable<string> CheckFeatureSettings(IConfiguration configuration, string environment)
    {
        var problems = new List<string>();
        var shop = configuration.ReadSection<ShopSettings>(ShopSettings.Section, problems);
        var broken = new List<ValidationResult>();
        Validator.TryValidateObject(shop, new ValidationContext(shop), broken, validateAllProperties: true);
        problems.AddRange(broken.Select(b => b.ErrorMessage!));
        var demoData = configuration.ReadSection<DemoDataSettings>(DemoDataSettings.Section, problems);
        if (environmentsForTrying.Contains(environment, StringComparer.OrdinalIgnoreCase))
            return problems;

        // In a real shop, simulated payments would give the goods away, and the password of the demo customer is public.
        if (shop.DemoPayment)
            problems.Add(notHere($"{ShopSettings.Section}:{nameof(ShopSettings.DemoPayment)}"));
        if (demoData.Enabled)
            problems.Add(notHere($"{DemoDataSettings.Section}:{nameof(DemoDataSettings.Enabled)}"));
        return problems;

        string notHere(string setting) => $"{setting} is true, but the environment is \"{environment}\", and it is only for Development and Demo.";
    }
}
