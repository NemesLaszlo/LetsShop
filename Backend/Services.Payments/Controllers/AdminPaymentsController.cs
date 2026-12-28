using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Payments.Controllers;

/// <summary>The payment of any order, for administrators.</summary>
[ApiController]
[Route("api/admin/orders/{id:guid}")]
[Authorize(nameof(Permission.OrderAdmin))]
public class AdminPaymentsController : ControllerBase
{
    /// <summary>Reads the payment, the refunds and the disputes of an order from Stripe, and takes over what changed.</summary>
    [HttpPost("sync")]
    public Task<AdminOrderDTO> Sync(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
