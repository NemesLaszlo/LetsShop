namespace LetsShop.Common.Models.DTOs;

/// <summary>A dispute as administrators see it. The answer to it is written in the Dashboard of Stripe.</summary>
public class DisputeDTO
{
    public required Guid Id { get; init; }

    public required Guid OrderId { get; init; }

    public required long OrderNumber { get; init; }

    /// <summary>The word of Stripe, such as <c>needs_response</c>.</summary>
    public required string Status { get; init; }

    /// <summary>The word of Stripe, such as <c>product_not_received</c>.</summary>
    public required string Reason { get; init; }

    public required long Amount { get; init; }

    /// <summary>The last moment for an answer.</summary>
    public DateTime? DueBy { get; init; }

    public required DateTime CreatedAt { get; init; }
}
