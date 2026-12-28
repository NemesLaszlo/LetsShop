using LetsShop.Common.Models.DTOs;
using LetsShop.Services.Orders.Models.History.DTOs;
using LetsShop.Services.Orders.Models.Refunds.DTOs;

namespace LetsShop.Services.Orders.Models.Orders.DTOs;

/// <summary>An order as administrators see it.</summary>
public class AdminOrderDTO : OrderDetailsDTO
{
    /// <summary>What the account was called when the order was placed.</summary>
    public required string Buyer { get; init; }

    public required IReadOnlyList<AdminRefundDTO> Refunds { get; init; }

    public required IReadOnlyList<DisputeDTO> Disputes { get; init; }

    /// <summary>What happened to it, oldest first.</summary>
    public required IReadOnlyList<OrderEventDTO> History { get; init; }

    /// <summary>Whether it is paid with real money. Null for a simulated payment, and before there is one.</summary>
    public bool? IsLive { get; init; }

    /// <summary>How much can be paid back now. Nothing while a dispute is open that forbids it.</summary>
    public required long Refundable { get; init; }

    /// <summary>What somebody has to look at, newest first.</summary>
    public required IReadOnlyList<AttentionDTO> OpenAttention { get; init; }

    /// <summary>The payment in the Dashboard of Stripe. Null when there is none.</summary>
    public string? PaymentUrl { get; init; }
}
