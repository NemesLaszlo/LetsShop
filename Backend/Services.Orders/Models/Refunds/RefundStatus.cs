namespace LetsShop.Services.Orders.Models.Refunds;

/// <summary>How far a refund is. Stored by name, at most 20 characters.</summary>
public enum RefundStatus
{
    /// <summary>It counts already, and Stripe has not confirmed it yet, or does not know it yet.</summary>
    Pending,
    Succeeded,

    /// <summary>The money did not go back. It never becomes anything else; another try is another refund.</summary>
    Failed
}
