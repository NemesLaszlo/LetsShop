using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Common;

public static class Startup
{
    /// <summary>Registers the section <c>ShopSettings</c>, which every feature reads through <c>IOptionsMonitor</c>.</summary>
    public static IServiceCollection AddShopSettings(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<ShopSettings>(configuration.GetSection(ShopSettings.Section));

    /// <summary>What is wrong with the settings, one sentence each.</summary>
    public static IEnumerable<string> CheckShopSettings(IConfiguration configuration)
    {
        var problems = new List<string>();
        var settings = configuration.ReadSection<ShopSettings>(ShopSettings.Section, problems);
        var broken = new List<ValidationResult>();
        Validator.TryValidateObject(settings, new ValidationContext(settings), broken, validateAllProperties: true);
        return problems.Concat(broken.Select(b => b.ErrorMessage!));
    }
}
