using System.ComponentModel.DataAnnotations;

namespace LetsShop.Services.Baskets.Models.DTOs;

/// <summary>Puts a product into the basket, or adds to what is there.</summary>
public class AddBasketItemDTO
{
    public required Guid ProductId { get; init; }

    [Range(1, BasketItem.MaxQuantity)]
    public required int Quantity { get; init; }
}
