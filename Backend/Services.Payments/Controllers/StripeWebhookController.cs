using LetsShop.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Payments.Controllers;

/// <summary>
/// Where Stripe reports what happened. It has no login: the signature in the header proves that Stripe sent it. Only Stripe calls it, so it
/// is not in the description of the API.
/// </summary>
[ApiController]
[Route("api/webhooks/stripe")]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class StripeWebhookController : ControllerBase
{
    private const int MaxEventBytes = 1024 * 1024;

    /// <summary>Takes one event. Any answer but 200 makes Stripe send it again later.</summary>
    // Without a parameter for the body: the signature is about its bytes, so nothing may read them as JSON before it is checked.
    [HttpPost]
    [RequestSizeLimit(MaxEventBytes)]
    public Task<IActionResult> Receive(CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
