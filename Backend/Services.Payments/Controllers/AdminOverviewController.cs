using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Payments.Models.Overview.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Payments.Controllers;

/// <summary>What an administrator sees first.</summary>
[ApiController]
[Route("api/admin/overview")]
[Authorize(nameof(Permission.OrderReader))]
public class AdminOverviewController : ControllerBase
{
    /// <summary>How many orders wait for what, and what a new shop still needs before it can sell.</summary>
    [HttpGet]
    public Task<ShopOverviewDTO> Get(CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
