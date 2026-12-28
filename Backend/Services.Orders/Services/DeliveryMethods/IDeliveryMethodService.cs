using LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;

namespace LetsShop.Services.Orders.Services.DeliveryMethods;

/// <summary>The ways to ship an order.</summary>
public interface IDeliveryMethodService
{
    /// <summary>Those that the checkout offers, in its order.</summary>
    Task<IReadOnlyList<DeliveryMethodDTO>> ListForShopAsync(CancellationToken cancelToken);

    /// <summary>All of them in the same order, also those that are switched off.</summary>
    Task<IReadOnlyList<AdminDeliveryMethodDTO>> ListAsync(CancellationToken cancelToken);

    Task<AdminDeliveryMethodDTO> CreateAsync(SaveDeliveryMethodDTO input, CancellationToken cancelToken);

    /// <summary>Changes one. Orders that exist keep the name and the price they have.</summary>
    Task<AdminDeliveryMethodDTO> ChangeAsync(Guid id, SaveDeliveryMethodDTO input, CancellationToken cancelToken);
}
