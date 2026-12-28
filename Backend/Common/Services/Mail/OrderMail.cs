namespace LetsShop.Common.Services.Mail;

/// <summary>What the mails say about an order. Amounts are in the smallest unit of the currency.</summary>
public sealed record OrderMail
{
    public required Guid Id { get; init; }

    public required long Number { get; init; }

    /// <summary>The email that the buyer gave for this order.</summary>
    public required string BuyerEmail { get; init; }

    public required string Currency { get; init; }

    public required IReadOnlyList<OrderMailItem> Items { get; init; }

    public required long Subtotal { get; init; }

    public required long DeliveryPrice { get; init; }

    public required long Total { get; init; }

    public required string DeliveryMethod { get; init; }

    public required string DeliveryTime { get; init; }

    /// <summary>The address in the lines of an envelope, the name first.</summary>
    public required IReadOnlyList<string> ShipTo { get; init; }

    /// <summary>The payment is simulated. The mail then says that no money moves.</summary>
    public required bool IsDemo { get; init; }
}
