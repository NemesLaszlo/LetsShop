namespace LetsShop.Common.Services.Audit;

/// <summary>
/// What the audit of the shop knows: what administrators and Stripe changed, and nothing that a customer does. Stored by name, so names
/// are only added. <see cref="IShopAuditService"/> writes them.
/// </summary>
public enum AuditKind
{
    // Catalog
    ProductCreated,
    ProductChanged,
    PictureAdded,
    PictureRemoved,
    PicturesOrdered,
    BrandCreated,
    BrandRenamed,
    BrandDeleted,
    ProductTypeCreated,
    ProductTypeRenamed,
    ProductTypeDeleted,

    /// <summary>With the change, the new stock and the note. What orders take is not in the audit.</summary>
    StockChanged,

    // Delivery
    DeliveryMethodCreated,
    DeliveryMethodChanged,

    // Orders
    OrderShipped,
    TrackingCorrected,
    OrderDelivered,

    /// <summary>By an administrator.</summary>
    OrderCanceled,
    AttentionCleared,

    // Money
    RefundRequested,

    /// <summary>Made in the Dashboard of Stripe, not here.</summary>
    RefundFromDashboard,

    /// <summary>The shop paid back what arrived for an order that was canceled already.</summary>
    LatePaymentRefunded,
    RefundFailed,
    DisputeOpened,
    DisputeClosed
}
