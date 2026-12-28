using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Common.Models.DTOs;
using LetsShop.Common.Settings;
using LetsShop.Services.Baskets.Models.DTOs;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Orders.Services.Checkout;
using LetsShop.Services.Orders.Services.Orders;
using LetsShop.Services.Orders.Services.States;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The orders of the signed-in customer. One of somebody else is not found.</summary>
[ApiController]
[Route("api/orders")]
[Authorize(nameof(Permission.Public))]
// The address is the same for everybody: a proxy must not give what one customer sees to the next.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrdersController(IOrderService orders, ICheckoutService checkout, IOrderCancelService cancellation) : ControllerBase
{
    /// <summary>One page of the own orders, newest first.</summary>
    [HttpGet]
    public Task<PaginationDTO<OrderDTO>> List([FromQuery] QueryPageDTO page, CancellationToken cancelToken) =>
        orders.ListAsync(User.GetAccountId(), page, cancelToken);

    /// <summary>One order.</summary>
    [HttpGet("{id:guid}")]
    public Task<OrderDTO> Get(Guid id, CancellationToken cancelToken) => orders.GetAsync(User.GetAccountId(), id, cancelToken);

    /// <summary>Orders what is in the basket. The order holds its goods and waits for the payment.</summary>
    [HttpPost]
    [EnableRateLimiting(RateLimits.NewOrder)]
    public Task<OrderDTO> Create([FromBody] CreateOrderDTO order, CancellationToken cancelToken) =>
        checkout.PlaceAsync(User.GetAccountId(), order, cancelToken);

    /// <summary>Cancels an order that is not paid yet.</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<OrderDTO> Cancel(Guid id, CancellationToken cancelToken)
    {
        await cancellation.CancelOwnAsync(User.GetAccountId(), id, cancelToken);
        return await orders.GetAsync(User.GetAccountId(), id, cancelToken);
    }

    /// <summary>Puts the items into the basket again, as far as they are in stock.</summary>
    [HttpPost("{id:guid}/to-basket")]
    public Task<BasketDTO> ToBasket(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
