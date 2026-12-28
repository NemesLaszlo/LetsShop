namespace LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;

/// <summary>A way to ship an order, as administrators see it.</summary>
public class AdminDeliveryMethodDTO : DeliveryMethodDTO
{
    /// <summary>False: the checkout does not offer it.</summary>
    public required bool IsActive { get; init; }

    /// <summary>Its place in the list of the checkout.</summary>
    public required int Position { get; init; }
}
