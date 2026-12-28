using System.ComponentModel.DataAnnotations;

namespace LetsShop.Services.Baskets.Models.DTOs;

/// <summary>Sets how many of a product are in the basket.</summary>
public class ChangeBasketItemDTO
{
    /// <summary>0 takes the product out.</summary>
    [Range(0, BasketItem.MaxQuantity)]
    public required int Quantity { get; init; }
}
