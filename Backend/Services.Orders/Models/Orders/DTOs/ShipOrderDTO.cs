using System.ComponentModel.DataAnnotations;

namespace LetsShop.Services.Orders.Models.Orders.DTOs;

/// <summary>Marks an order as shipped, or corrects its tracking number.</summary>
public class ShipOrderDTO
{
    /// <summary>Null when the carrier gives none.</summary>
    [StringLength(Order.TrackingNumberLength)]
    public string? TrackingNumber { get; init; }
}
