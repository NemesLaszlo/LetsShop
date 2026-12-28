namespace LetsShop.Services.Orders.Models.Refunds;

/// <summary>Where a refund comes from. Stored by name, at most 20 characters.</summary>
public enum RefundSource
{
    /// <summary>An administrator made it here.</summary>
    Admin,

    /// <summary>The shop pays back what arrived for an order that was canceled already.</summary>
    LatePayment,

    /// <summary>Somebody made it in the Dashboard of Stripe.</summary>
    Dashboard
}
