using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Payments.Models.Refunds.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Payments.Controllers;

/// <summary>Paying money back.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(nameof(Permission.OrderAdmin))]
public class AdminRefundsController : ControllerBase
{
    /// <summary>One page of all refunds, newest first.</summary>
    [HttpGet("refunds")]
    public Task<PaginationDTO<AdminRefundListItemDTO>> Search([FromQuery] QueryRefundDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Pays back an order or a part of it.</summary>
    [HttpPost("orders/{id:guid}/refunds")]
    public Task<AdminOrderDTO> Create(Guid id, [FromBody] CreateRefundDTO refund, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();
}
