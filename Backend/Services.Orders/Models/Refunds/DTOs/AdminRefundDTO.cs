namespace LetsShop.Services.Orders.Models.Refunds.DTOs;

/// <summary>A refund as administrators see it.</summary>
public class AdminRefundDTO : RefundDTO
{
    public required RefundSource Source { get; init; }

    public required string Reason { get; init; }

    /// <summary>Who made it. Null when nobody made it here, and when the account was deleted.</summary>
    public string? Administrator { get; init; }
}
