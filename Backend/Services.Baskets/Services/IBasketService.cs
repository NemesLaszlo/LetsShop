using LetsShop.Services.Baskets.Models.DTOs;

namespace LetsShop.Services.Baskets.Services;

/// <summary>
/// The basket of a request: that of the account, or without a login that of the browser. A basket takes nothing out of the stock, so what
/// is in it can be sold out or switched off later. It then says so, and stays until the customer changes it.
/// </summary>
public interface IBasketService
{
    /// <param name="accountId">Null for a visitor.</param>
    /// <param name="cancelToken">Ends the work.</param>
    Task<BasketDTO> GetAsync(Guid? accountId, CancellationToken cancelToken);

    /// <summary>Adds to what is there, up to <see cref="Models.BasketItem.MaxQuantity"/>.</summary>
    Task<BasketDTO> AddAsync(Guid? accountId, Guid productId, int quantity, CancellationToken cancelToken);

    /// <summary>Sets how many there are, also of a product that is not in the basket yet. 0 takes it out.</summary>
    Task<BasketDTO> SetQuantityAsync(Guid? accountId, Guid productId, int quantity, CancellationToken cancelToken);

    Task<BasketDTO> RemoveAsync(Guid? accountId, Guid productId, CancellationToken cancelToken);

    Task<BasketDTO> ClearAsync(Guid? accountId, CancellationToken cancelToken);
}
