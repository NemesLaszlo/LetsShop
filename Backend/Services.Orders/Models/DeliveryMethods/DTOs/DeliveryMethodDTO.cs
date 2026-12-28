namespace LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;

/// <summary>A way to ship an order, as the checkout offers it.</summary>
public class DeliveryMethodDTO
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    /// <summary>A text for people, such as <c>1 to 2 days</c>.</summary>
    public required string DeliveryTime { get; init; }

    public required string Description { get; init; }

    public required long Price { get; init; }
}
