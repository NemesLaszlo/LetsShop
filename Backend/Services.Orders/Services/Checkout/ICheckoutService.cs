using LetsShop.Services.Orders.Models.Orders.DTOs;

namespace LetsShop.Services.Orders.Services.Checkout;

/// <summary>Makes an order from a basket.</summary>
public interface ICheckoutService
{
    /// <summary>
    /// Orders what is in the basket of the account. The same checkout sent again gives the same order, as long as that is unpaid. Another
    /// unpaid order of the account is canceled first.
    /// </summary>
    Task<OrderDTO> PlaceAsync(Guid accountId, CreateOrderDTO input, CancellationToken cancelToken);
}
