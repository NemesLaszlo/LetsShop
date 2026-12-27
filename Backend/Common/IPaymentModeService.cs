namespace LetsShop.Common;

/// <summary>How the shop takes payments.</summary>
public enum PaymentMode
{
    /// <summary>There are no keys of Stripe. The shop runs, and its checkout says that payments are not set up.</summary>
    NotConfigured,

    /// <summary>One click marks an order as paid, and no money moves.</summary>
    Demo,

    /// <summary>Payments go through Stripe.</summary>
    Stripe
}

/// <summary>The one place that says how the shop takes payments. The settings decide it, and it stays the same until a restart.</summary>
public interface IPaymentModeService
{
    PaymentMode Mode { get; }

    /// <summary>True with live keys, when real money moves. False with test keys and in the other modes.</summary>
    bool IsLive { get; }

    /// <summary>The key with which the payment form in the browser asks Stripe. Everybody may see it. Null in the other modes.</summary>
    string? PublishableKey { get; }
}
