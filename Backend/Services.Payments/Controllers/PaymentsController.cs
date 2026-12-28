using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Payments.Models.Payments.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LetsShop.Services.Payments.Controllers;

/// <summary>The payment of an own order. One of somebody else is not found.</summary>
[ApiController]
[Route("api/orders/{id:guid}")]
[Authorize(nameof(Permission.Public))]
public class PaymentsController : ControllerBase
{
    /// <summary>Starts the payment, or goes on with the one that was started.</summary>
    [HttpPost("payment")]
    [EnableRateLimiting(RateLimits.Payment)]
    public Task<PaymentDTO> Start(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Asks Stripe how the payment is. Whatever the form in the browser says, only this answer tells whether the order is paid.</summary>
    [HttpPost("payment/refresh")]
    [EnableRateLimiting(RateLimits.Payment)]
    public Task<OrderDTO> Refresh(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Simulates a payment. Not found unless the shop simulates payments.</summary>
    [HttpPost("demo-payment")]
    public Task<OrderDTO> PayDemo(Guid id, [FromBody] PayDemoDTO payment, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
