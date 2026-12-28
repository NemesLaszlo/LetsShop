namespace LetsShop.Services.Orders.Models.History;

/// <summary>What happened to an order. Stored by name, at most 40 characters.</summary>
public enum OrderEventType
{
    Created,
    Paid,
    Canceled,
    Shipped,
    TrackingCorrected,
    Delivered,

    /// <summary>All of its money went back.</summary>
    Refunded,

    /// <summary>Money that had gone back is there again: a refund failed after all, or the shop won a dispute.</summary>
    RefundedUndone,
    DisputeChanged,

    /// <summary>Somebody has to look at it. Open until <see cref="OrderEvent.ClosedAt"/>.</summary>
    AttentionSet,
    AttentionCleared,

    /// <summary>A note of an administrator.</summary>
    Note
}
