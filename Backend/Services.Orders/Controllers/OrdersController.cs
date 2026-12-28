using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Common.Models.DTOs;
using LetsShop.Common.Settings;
using LetsShop.Services.Baskets.Models.DTOs;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The orders of the signed-in customer. One of somebody else is not found.</summary>
[ApiController]
[Route("api/orders")]
[Authorize(nameof(Permission.Public))]
public class OrdersController : ControllerBase
{
    /// <summary>One page of the own orders, newest first.</summary>
    [HttpGet]
    public Task<PaginationDTO<OrderDTO>> List([FromQuery] QueryPageDTO page, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>One order.</summary>
    [HttpGet("{id:guid}")]
    public Task<OrderDTO> Get(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Orders what is in the basket. The order holds its goods and waits for the payment.</summary>
    [HttpPost]
    [EnableRateLimiting(RateLimits.NewOrder)]
    public Task<OrderDTO> Create([FromBody] CreateOrderDTO order, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Cancels an order that is not paid yet.</summary>
    [HttpPost("{id:guid}/cancel")]
    public Task<OrderDTO> Cancel(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Puts the items into the basket again, as far as they are in stock.</summary>
    [HttpPost("{id:guid}/to-basket")]
    public Task<BasketDTO> ToBasket(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
