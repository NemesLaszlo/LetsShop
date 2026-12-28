using LetsShop.Common.Services.Mail;
using LetsShop.Services.Email.Services.Texts;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Email.Services.Shop;

internal static class ShopMailRegistration
{
    /// <summary>Registers the mails about orders.</summary>
    /// <param name="services">The services.</param>
    /// <param name="publicUrl">The address of the shop, for the links.</param>
    public static IServiceCollection AddShopMail(this IServiceCollection services, string publicUrl) =>
        services.AddSingleton(new MailLinks(publicUrl)).AddScoped<IShopMailService, ShopMailService>();
}
