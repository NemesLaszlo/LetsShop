namespace LetsShop.Common.Services.Payments;

/// <summary>Why an unpaid order was canceled. Stored by name, at most 20 characters.</summary>
public enum CancelReason
{
    Customer,
    Administrator,

    /// <summary>It was not paid in time.</summary>
    Expired,

    /// <summary>The customer started another checkout.</summary>
    NewCheckout,

    /// <summary>The payment was declined too often.</summary>
    TooManyTries,

    /// <summary>The payment was canceled at Stripe.</summary>
    StripeCanceled,

    /// <summary>Stripe does not know the payment. The shop probably has the keys of another account now.</summary>
    PaymentUnknown,

    /// <summary>Stripe takes no payment as small as the total.</summary>
    AmountTooSmall
}
