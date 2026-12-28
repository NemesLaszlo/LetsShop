using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Services.Amounts;

namespace LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;

/// <summary>A new way to ship an order, or a change of one. Orders that exist keep what they have.</summary>
public class SaveDeliveryMethodDTO
{
    [Required, StringLength(DeliveryMethod.NameLength)]
    public required string Name { get; init; }

    [Required, StringLength(DeliveryMethod.DeliveryTimeLength)]
    public required string DeliveryTime { get; init; }

    [Required(AllowEmptyStrings = true), StringLength(DeliveryMethod.DescriptionLength)]
    public required string Description { get; init; }

    /// <summary>0 is free.</summary>
    [Range(0, OrderMath.MaxTotal)]
    public required long Price { get; init; }

    public required bool IsActive { get; init; }

    /// <summary>Its place in the list of the checkout, the lowest first.</summary>
    [Range(0, 1000)]
    public required int Position { get; init; }
}
