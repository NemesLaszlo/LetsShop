using LetsShop.Common;
using LetsShop.Common.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>What the shop knows about the signed-in customer.</summary>
[ApiController]
[Route("api/customers/me")]
[Authorize(nameof(Permission.Public))]
public class OwnDataController : ControllerBase
{
    /// <summary>A ZIP file with the profile, the addresses, the basket and the orders.</summary>
    [HttpGet("export")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/zip")]
    public Task<IActionResult> Export(CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
