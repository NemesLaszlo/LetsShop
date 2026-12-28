using LetsShop.Common;
using LetsShop.Common.Settings;
using LetsShop.Services.Baskets.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LetsShop.Services.Baskets.Controllers;

/// <summary>The basket of the account or, without a login, of the browser.</summary>
[ApiController]
[Route("api/basket")]
[AllowAnonymous]
public class BasketController : ControllerBase
{
    /// <summary>What is in the basket, with the prices and the stock of now.</summary>
    [HttpGet]
    public Task<BasketDTO> Get(CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Puts a product into the basket, or adds to what is there.</summary>
    [HttpPost("items")]
    [EnableRateLimiting(RateLimits.BasketChange)]
    public Task<BasketDTO> AddItem([FromBody] AddBasketItemDTO item, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Sets how many of a product are in the basket.</summary>
    [HttpPut("items/{productId:guid}")]
    [EnableRateLimiting(RateLimits.BasketChange)]
    public Task<BasketDTO> ChangeItem(Guid productId, [FromBody] ChangeBasketItemDTO item, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Takes a product out of the basket.</summary>
    [HttpDelete("items/{productId:guid}")]
    [EnableRateLimiting(RateLimits.BasketChange)]
    public Task<BasketDTO> RemoveItem(Guid productId, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Empties the basket.</summary>
    [HttpDelete]
    [EnableRateLimiting(RateLimits.BasketChange)]
    public Task<BasketDTO> Clear(CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
