namespace LetsShop.Services.Orders.Models.Orders.DTOs;

/// <summary>A line of an order, with name, brand and price as they were when it was placed.</summary>
public class OrderItemDTO
{
    public required Guid ProductId { get; init; }

    public required string Name { get; init; }

    public required string Brand { get; init; }

    public required long UnitPrice { get; init; }

    public required int Quantity { get; init; }

    /// <summary>The picture that the product has now. Null when there is none.</summary>
    public Guid? PictureId { get; init; }
}
