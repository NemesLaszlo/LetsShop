namespace LetsShop.Services.Orders.Models.Refunds.DTOs;

/// <summary>A refund as the buyer sees it.</summary>
public class RefundDTO
{
    public required Guid Id { get; init; }

    public required long Amount { get; init; }

    public required RefundStatus Status { get; init; }

    public required DateTime CreatedAt { get; init; }
}
