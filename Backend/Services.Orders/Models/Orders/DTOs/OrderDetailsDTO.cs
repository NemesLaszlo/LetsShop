using LetsShop.Services.Orders.Models.Addresses.DTOs;

namespace LetsShop.Services.Orders.Models.Orders.DTOs;

/// <summary>What customers and administrators both see of an order.</summary>
public abstract class OrderDetailsDTO
{
    public required Guid Id { get; init; }

    /// <summary>What people call the order.</summary>
    public required long Number { get; init; }

    public required DateTime CreatedAt { get; init; }

    public required OrderStatus Status { get; init; }

    public required IReadOnlyList<OrderItemDTO> Items { get; init; }

    public required long Subtotal { get; init; }

    public required long DeliveryPrice { get; init; }

    public required long Total { get; init; }

    /// <summary>What was paid back or is on its way.</summary>
    public required long RefundedAmount { get; init; }

    /// <summary>Where the mails about this order go.</summary>
    public required string Email { get; init; }

    public required PostalAddressDTO Address { get; init; }

    /// <summary>The name of the delivery method.</summary>
    public required string DeliveryMethod { get; init; }

    public required string DeliveryTime { get; init; }

    public string? TrackingNumber { get; init; }

    /// <summary>Until then an unpaid order holds its goods. Null for all others, and while a bank works on the payment.</summary>
    public DateTime? ReservedUntil { get; init; }

    /// <summary>The payment form can be opened now.</summary>
    public required bool CanPay { get; init; }

    public required bool CanCancel { get; init; }

    /// <summary>Why the last try to pay failed.</summary>
    public string? PaymentError { get; init; }

    /// <summary>The payment is simulated. No money moves.</summary>
    public required bool IsDemo { get; init; }
}
