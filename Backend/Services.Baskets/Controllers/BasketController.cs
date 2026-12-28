using LetsShop.Common.Authorization;
using LetsShop.Common.Settings;
using LetsShop.Services.Baskets.Models.DTOs;
using LetsShop.Services.Baskets.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LetsShop.Services.Baskets.Controllers;

/// <summary>The basket of the account or, without a login, of the browser.</summary>
[ApiController]
[Route("api/basket")]
[AllowAnonymous]
// The address is the same for everybody: a proxy must not give the basket of one visitor to the next.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BasketController(IBasketService baskets) : ControllerBase
{
    /// <summary>What is in the basket, with the prices and the stock of now.</summary>
    [HttpGet]
    public Task<BasketDTO> Get(CancellationToken cancelToken) => baskets.GetAsync(User.FindAccountId(), cancelToken);

    /// <summary>Puts a product into the basket, or adds to what is there.</summary>
    [HttpPost("items")]
    [EnableRateLimiting(RateLimits.BasketChange)]
    public Task<BasketDTO> AddItem([FromBody] AddBasketItemDTO item, CancellationToken cancelToken) =>
        baskets.AddAsync(User.FindAccountId(), item.ProductId, item.Quantity, cancelToken);

    /// <summary>Sets how many of a product are in the basket.</summary>
    [HttpPut("items/{productId:guid}")]
    [EnableRateLimiting(RateLimits.BasketChange)]
    public Task<BasketDTO> ChangeItem(Guid productId, [FromBody] ChangeBasketItemDTO item, CancellationToken cancelToken) =>
        baskets.SetQuantityAsync(User.FindAccountId(), productId, item.Quantity, cancelToken);

    /// <summary>Takes a product out of the basket.</summary>
    [HttpDelete("items/{productId:guid}")]
    [EnableRateLimiting(RateLimits.BasketChange)]
    public Task<BasketDTO> RemoveItem(Guid productId, CancellationToken cancelToken) =>
        baskets.RemoveAsync(User.FindAccountId(), productId, cancelToken);

    /// <summary>Empties the basket.</summary>
    [HttpDelete]
    [EnableRateLimiting(RateLimits.BasketChange)]
    public Task<BasketDTO> Clear(CancellationToken cancelToken) => baskets.ClearAsync(User.FindAccountId(), cancelToken);
}
