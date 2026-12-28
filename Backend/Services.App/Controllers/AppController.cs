using System.Reflection;
using LetsShop.Common.Services.Amounts;
using LetsShop.Common.Services.Mail;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Services.App.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.App.Controllers;

/// <summary>What the frontend asks before anybody has logged in.</summary>
[ApiController]
[Route("api/app")]
public class AppController(IOptionsMonitor<ShopSettings> shopSettings, IOptionsMonitor<DemoDataSettings> demoData, IPaymentModeService payments,
    IShopMailService mail) : ControllerBase
{
    // "2.0.0+<commit>" as the build writes it.
    private static readonly string version = typeof(AppController).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    /// <summary>
    /// The name, the version and what the pages need to know about the shop. A page that was loaded from an older version can then ask
    /// for a reload.
    /// </summary>
    [HttpGet, AllowAnonymous]
    public AppInfoDTO GetInfo()
    {
        var shop = shopSettings.CurrentValue;
        return new()
        {
            Name = ApplicationInfo.Name,
            Logo = ApplicationInfo.LogoUrl,
            Version = version,
            Demo = demoData.CurrentValue.Enabled,
            Shop = new()
            {
                Currency = shop.Currency,
                CurrencyDigits = Money.DigitsOf(shop.Currency),
                Countries = shop.GetCountries(),
                ReservationMinutes = shop.ReservationMinutes,
                Links = new()
                {
                    Contact = ApplicationInfo.ContactUrl,
                    Terms = ApplicationInfo.TermsUrl,
                    Privacy = ApplicationInfo.PrivacyUrl,
                    Returns = shop.ReturnsUrl is { Length: > 0 } returns ? returns : null
                }
            },
            Payments = new()
            {
                Mode = payments.Mode,
                PublishableKey = payments.PublishableKey,
                IsTest = payments.Mode == PaymentMode.Stripe ? !payments.IsLive : null
            },
            Pictures = new() { MaxUploadBytes = PictureLimits.MaxUploadBytes, MaxPictures = PictureLimits.MaxPictures },
            Mail = mail.IsEnabled
        };
    }
}
