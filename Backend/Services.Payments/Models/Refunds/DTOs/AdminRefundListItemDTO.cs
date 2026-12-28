using LetsShop.Services.Orders.Models.Refunds.DTOs;

namespace LetsShop.Services.Payments.Models.Refunds.DTOs;

/// <summary>A refund on the list of all refunds.</summary>
public class AdminRefundListItemDTO : AdminRefundDTO
{
    public required Guid OrderId { get; init; }

    public required long OrderNumber { get; init; }
}
