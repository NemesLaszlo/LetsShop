using LetsShop.Common;
using LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The ways to ship an order.</summary>
[ApiController]
[Route("api/delivery-methods")]
[AllowAnonymous]
public class DeliveryMethodsController : ControllerBase
{
    /// <summary>Those that the checkout offers, in its order.</summary>
    [HttpGet]
    public Task<IReadOnlyList<DeliveryMethodDTO>> List(CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
