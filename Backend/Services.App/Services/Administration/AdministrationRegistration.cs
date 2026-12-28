using LetsShop.Common.Services.Audit;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.App.Services.Administration;

internal static class AdministrationRegistration
{
    /// <summary>Registers what the pages of the administrators need: the audit.</summary>
    public static IServiceCollection AddAdministrationServices(this IServiceCollection services) =>
        services.AddScoped<IShopAuditService, ShopAuditService>();
}
