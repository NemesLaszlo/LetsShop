using LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;
using LetsShop.Services.Orders.Services.DeliveryMethods;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The ways to ship an order.</summary>
[ApiController]
[Route("api/delivery-methods")]
[AllowAnonymous]
public class DeliveryMethodsController(IDeliveryMethodService methods) : ControllerBase
{
    /// <summary>Those that the checkout offers, in its order.</summary>
    [HttpGet]
    public Task<IReadOnlyList<DeliveryMethodDTO>> List(CancellationToken cancelToken) => methods.ListForShopAsync(cancelToken);
}
