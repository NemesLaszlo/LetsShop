using LetsShop.Common.Services.Payments;
using LetsShop.Services.Orders.Models.History;

namespace LetsShop.Services.Orders.Services.States;

/// <summary>What the history of an order says about a cancellation.</summary>
internal static class CancelReasons
{
    public static OrderActor ActorOf(CancelReason reason) => reason switch
    {
        CancelReason.Customer or CancelReason.NewCheckout => OrderActor.Customer,
        CancelReason.Administrator => OrderActor.Administrator,
        CancelReason.StripeCanceled => OrderActor.Stripe,
        _ => OrderActor.Shop
    };

    /// <summary>A sentence for administrators. Null when a person canceled the order, because the history names that person.</summary>
    public static string? NoteOf(CancelReason reason) => reason switch
    {
        CancelReason.Customer or CancelReason.Administrator => null,
        CancelReason.NewCheckout => "The customer started another checkout.",
        CancelReason.Expired => "The time to pay was over.",
        CancelReason.TooManyTries => "The payment failed too often.",
        CancelReason.StripeCanceled => "The payment was canceled at Stripe.",
        CancelReason.PaymentUnknown => "Stripe does not know the payment.",
        CancelReason.AmountTooSmall => "Stripe takes no payment as small as the total.",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null)
    };
}
