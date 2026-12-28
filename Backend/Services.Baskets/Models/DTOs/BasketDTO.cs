namespace LetsShop.Services.Baskets.Models.DTOs;

/// <summary>The basket of the session or of the visitor.</summary>
public class BasketDTO
{
    public required IReadOnlyList<BasketItemDTO> Items { get; init; }

    public required long Subtotal { get; init; }
}
