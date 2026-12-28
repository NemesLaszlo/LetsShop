using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Common.Models.DTOs;
using LetsShop.Services.Payments.Models.Disputes.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Payments.Controllers;

/// <summary>The disputes of all orders. They are answered in the Dashboard of Stripe.</summary>
[ApiController]
[Route("api/admin/disputes")]
[Authorize(nameof(Permission.OrderAdmin))]
public class AdminDisputesController : ControllerBase
{
    /// <summary>One page of them, newest first.</summary>
    [HttpGet]
    public Task<PaginationDTO<DisputeDTO>> Search([FromQuery] QueryDisputeDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();
}
