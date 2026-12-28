using CommonLibraries;
using LetsShop.Common.Services.Orders;
using LetsShop.Common.Services.Payments;
using LetsShop.Services.Orders.Models.Addresses;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Refunds;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Orders.Models.Orders;

/// <summary>
/// An order, with copies of everything that must not change afterwards: address, delivery, names and prices. Amounts are in the smallest
/// unit of <see cref="Currency"/>.
/// </summary>
/// <remarks>
/// Customers, administrators, jobs and Stripe change an order at the same moment, perhaps on different servers. So a change is an
/// <c>ExecuteUpdateAsync</c> with the old state in its condition, together with <see cref="Version"/> + 1, and it stands first in the
/// transaction: two changes of one order then wait for each other here and never at one of its child rows.
/// </remarks>
public class Order : DbModel<Order>
{
    public const int BuyerNameLength = 100;
    public const int EmailLength = 255;
    public const int PaymentErrorLength = 500;
    public const int TrackingNumberLength = 100;
    public const int AttentionLength = IOrderAttentionService.TextLength;

    /// <summary>After so many tries nobody can pay the order any more.</summary>
    public const int MaxFailedPayments = 10;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>What people call it: the first order is 100001.</summary>
    public required long Number { get; init; }

    /// <summary>Whose it is. Null after the account was deleted: the shop still has to ship it, pay it back and answer a bank.</summary>
    public Guid? AccountId { get; set; }

    /// <summary>What the account was called.</summary>
    public required string BuyerName { get; init; }

    /// <summary>Where the mails about this order go.</summary>
    public required string BuyerEmail { get; init; }

    /// <summary>The same in lower case, for the search of the administrators.</summary>
    public required string SearchEmail { get; init; }

    /// <summary>Chosen by the browser for one checkout, so a request that is sent twice places one order.</summary>
    public required Guid CheckoutId { get; init; }

    public OrderStatus Status { get; set; }

    /// <summary>Only when it is <see cref="OrderStatus.Canceled"/>.</summary>
    public CancelReason? CancelReason { get; set; }

    /// <summary>The currency of the shop when it was placed, such as <c>usd</c>.</summary>
    public required string Currency { get; init; }

    public required long Subtotal { get; init; }

    public required long DeliveryPrice { get; init; }

    public required long Total { get; init; }

    public required string DeliveryMethodName { get; init; }

    public required string DeliveryTime { get; init; }

    public required string ShipFirstName { get; init; }

    public required string ShipLastName { get; init; }

    public required string ShipLine1 { get; init; }

    public string? ShipLine2 { get; init; }

    public required string ShipCity { get; init; }

    public string? ShipState { get; init; }

    public required string ShipPostalCode { get; init; }

    public required string ShipCountry { get; init; }

    /// <summary>Until then an unpaid order holds its goods. Null for all others.</summary>
    public DateTime? ReservedUntil { get; set; }

    public required PaymentKind PaymentKind { get; init; }

    /// <summary>The payment at Stripe, <c>pi_...</c>. Null before the customer opened the payment form, and for a simulated payment.</summary>
    public string? PaymentIntentId { get; set; }

    /// <summary>Whether that payment is one with real money. Null while there is none.</summary>
    public bool? IsLive { get; set; }

    /// <summary>A bank is working on the payment, which can take days. The order is then not canceled when its time is over.</summary>
    public bool IsPaymentProcessing { get; set; }

    /// <summary>Why the last try failed, as Stripe tells it to customers.</summary>
    public string? PaymentError { get; set; }

    /// <summary>How many tries failed.</summary>
    public int FailedPayments { get; set; }

    /// <summary>The failed try that was counted last, so that looking twice does not count it twice.</summary>
    public string? LastFailedChargeId { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime? ShippedAt { get; set; }

    public string? TrackingNumber { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public DateTime? CanceledAt { get; set; }

    /// <summary>What was paid back or is on its way. A refund that fails is taken off again.</summary>
    public long RefundedAmount { get; set; }

    /// <summary>What a bank took back in disputes that the shop lost.</summary>
    public long LostAmount { get; set; }

    /// <summary>A dispute is open, and Stripe refuses to pay anything back until it is closed.</summary>
    public bool RefundsBlocked { get; set; }

    /// <summary>The newest text that an administrator has not cleared yet. The history has the others.</summary>
    public string? Attention { get; set; }

    /// <summary>
    /// Goes up with each change, so that a change always changes a value. With <c>UseAffectedRows=true</c> in its connection string, MySQL
    /// does not count a row that stays the same.
    /// </summary>
    public long Version { get; set; }

    public required DateTime CreatedAt { get; init; }

    public List<OrderItem> Items { get; } = [];

    public List<OrderEvent> History { get; } = [];

    public List<Refund> Refunds { get; } = [];

    protected override void OnModelCreating(EntityTypeBuilder<Order> builder)
    {
        // The last line of defense: whatever goes wrong in the code, nobody gets back more than was paid.
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Orders_Total", "[Total] > 0 AND [Total] = [Subtotal] + [DeliveryPrice]");
            table.HasCheckConstraint("CK_Orders_RefundedAmount", "[RefundedAmount] >= 0");
            table.HasCheckConstraint("CK_Orders_LostAmount", "[LostAmount] >= 0");
            table.HasCheckConstraint("CK_Orders_MoneyBack", "[RefundedAmount] + [LostAmount] <= [Total]");
        });
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.BuyerName).HasMaxLength(BuyerNameLength);
        builder.Property(o => o.BuyerEmail).HasMaxLength(EmailLength);
        builder.Property(o => o.SearchEmail).HasMaxLength(EmailLength);
        builder.Property(o => o.Status).HasMaxLength(20);
        builder.Property(o => o.CancelReason).HasMaxLength(20);
        builder.Property(o => o.Currency).HasMaxLength(3);
        builder.Property(o => o.DeliveryMethodName).HasMaxLength(DeliveryMethod.NameLength);
        builder.Property(o => o.DeliveryTime).HasMaxLength(DeliveryMethod.DeliveryTimeLength);
        builder.Property(o => o.ShipFirstName).HasMaxLength(Address.NameLength);
        builder.Property(o => o.ShipLastName).HasMaxLength(Address.NameLength);
        builder.Property(o => o.ShipLine1).HasMaxLength(Address.LineLength);
        builder.Property(o => o.ShipLine2).HasMaxLength(Address.LineLength);
        builder.Property(o => o.ShipCity).HasMaxLength(Address.CityLength);
        builder.Property(o => o.ShipState).HasMaxLength(Address.StateLength);
        builder.Property(o => o.ShipPostalCode).HasMaxLength(Address.PostalCodeLength);
        builder.Property(o => o.ShipCountry).HasMaxLength(Address.CountryLength);
        builder.Property(o => o.PaymentKind).HasMaxLength(10);
        builder.Property(o => o.PaymentIntentId).HasMaxLength(100);
        builder.Property(o => o.PaymentError).HasMaxLength(PaymentErrorLength);
        builder.Property(o => o.LastFailedChargeId).HasMaxLength(100);
        builder.Property(o => o.TrackingNumber).HasMaxLength(TrackingNumberLength);
        builder.Property(o => o.Attention).HasMaxLength(AttentionLength);
        builder.HasIndex(o => o.Number).IsUnique();
        builder.HasIndex(o => new { o.AccountId, o.CheckoutId }).IsUnique();
        builder.HasIndex(o => o.PaymentIntentId).IsUnique();
        // The orders of a customer, those whose time is over, and the list of the administrators.
        builder.HasIndex(o => new { o.AccountId, o.CreatedAt });
        builder.HasIndex(o => new { o.Status, o.ReservedUntil });
        builder.HasIndex(o => new { o.Status, o.Number });
        // The search for a part of an email looks at each order. This index has the email and the state, so it reads whole orders only for
        // those that match.
        builder.HasIndex(o => new { o.Number, o.SearchEmail, o.Status });
    }
}
