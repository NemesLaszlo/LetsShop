using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Validation;

namespace LetsShop.Services.Orders.Models.Orders.DTOs;

/// <summary>Marks an order as shipped, or corrects its tracking number.</summary>
public class ShipOrderDTO
{
    /// <summary>Null when the carrier gives none.</summary>
    [StringLength(Order.TrackingNumberLength), PlainText]
    public string? TrackingNumber { get; init; }
}
