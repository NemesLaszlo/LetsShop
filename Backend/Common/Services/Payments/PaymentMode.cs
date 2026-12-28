namespace LetsShop.Common.Services.Payments;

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
