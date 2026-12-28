using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Services.Payments.Settings;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Payments.Services.Mode;

internal sealed class PaymentModeService(StripeSettings stripe, IOptionsMonitor<ShopSettings> shop) : IPaymentModeService
{
    // The keys come first: a shop that has them must never mark an order as paid by a click. The start has checked that both are there.
    public PaymentMode Mode => stripe.SecretKey.Length > 0 ? PaymentMode.Stripe
        : shop.CurrentValue.DemoPayment ? PaymentMode.Demo
        : PaymentMode.NotConfigured;

    public bool IsLive => StripeKeys.IsLive(stripe.SecretKey);

    public string? PublishableKey => Mode == PaymentMode.Stripe ? stripe.PublishableKey : null;
}
