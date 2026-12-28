using LetsShop.Services.Orders.Models.Refunds.DTOs;

namespace LetsShop.Services.Orders.Models.Orders.DTOs;

/// <summary>An order as its buyer sees it.</summary>
public class OrderDTO : OrderDetailsDTO
{
    public required IReadOnlyList<RefundDTO> Refunds { get; init; }
}
