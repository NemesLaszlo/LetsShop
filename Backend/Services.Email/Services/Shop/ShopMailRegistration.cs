using LetsShop.Common.Services.Mail;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Email.Services.Shop;

internal static class ShopMailRegistration
{
    /// <summary>Registers the mails about orders.</summary>
    public static IServiceCollection AddShopMail(this IServiceCollection services) => services.AddScoped<IShopMailService, ShopMailService>();
}
