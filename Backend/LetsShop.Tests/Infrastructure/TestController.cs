using LetsShop.Common.Authorization;
using LetsShop.Common.Services.Mail;
using LetsShop.Database;
using LetsShop.Services.FileStorage.Services;
using LetsShop.Tests.Harness;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Infrastructure;

/// <summary>A stand-in for the controllers of later features. Only tests that add it have it.</summary>
[ApiController]
[Route("api/test")]
public class TestController(IFileStore files) : ControllerBase
{
    public static void Add(IServiceCollection services) =>
        services.AddSingleton<SlowRequest>().AddControllers().AddApplicationPart(typeof(TestController).Assembly);

    [HttpGet("file"), AllowAnonymous]
    public Task<IActionResult> GetFile(string key, CancellationToken cancelToken) => this.SendFileAsync(files, key, "image/webp", cancelToken);

    [HttpGet("slow"), AllowAnonymous]
    public async Task<string> GetSlowly([FromServices] SlowRequest request)
    {
        request.Arrived.SetResult();
        await request.MayEnd.Task;
        return "done";
    }

    [HttpGet("broken"), AllowAnonymous]
    public string Fail() => throw new InvalidOperationException("Password=hidden");

    [HttpGet("input"), AllowAnonymous]
    public int GetInput([System.ComponentModel.DataAnnotations.Range(1, 10)] int number) => number;

    [HttpPost("body"), AllowAnonymous, RequestSizeLimit(100)]
    public string Post([FromBody] string text) => text;

    [HttpGet("bad"), AllowAnonymous]
    public string FailAsKestrel() => throw new BadHttpRequestException("hidden", StatusCodes.Status400BadRequest);

    /// <returns>The host of the request, as the application sees it.</returns>
    [HttpPost("mail"), AllowAnonymous]
    public async Task<string> WriteMail([FromServices] AppDb db, [FromServices] IShopMailService mails, CancellationToken cancelToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancelToken);
        await mails.AddOrderPaidAsync(TestMails.Order(), cancelToken);
        await transaction.CommitAsync(cancelToken);
        return Request.Host.Host;
    }

    [HttpGet("admins"), Authorize(nameof(Permission.SuperAdmin))]
    public string GetForAdmins() => "a secret";

    /// <summary>Has no attribute about logins, as somebody could forget it.</summary>
    [HttpGet("forgotten")]
    public string GetForgotten() => "a secret";
}

/// <summary>Lets a test decide how long a request takes, so that it does not depend on the speed of the computer.</summary>
public class SlowRequest
{
    public TaskCompletionSource Arrived { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource MayEnd { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
