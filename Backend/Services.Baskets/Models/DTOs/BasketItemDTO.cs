namespace LetsShop.Services.Baskets.Models.DTOs;

/// <summary>A line of a basket, with the name, the price and the stock of now.</summary>
public class BasketItemDTO
{
    public required Guid ProductId { get; init; }

    public required string Name { get; init; }

    public required long UnitPrice { get; init; }

    /// <summary>The first picture of the product. Null when there is none.</summary>
    public Guid? PictureId { get; init; }

    public required int Quantity { get; init; }

    public required long LineTotal { get; init; }

    /// <summary>How many are in stock.</summary>
    public required int Available { get; init; }

    /// <summary>Null when it can be ordered.</summary>
    public BasketProblem? Problem { get; init; }
}
