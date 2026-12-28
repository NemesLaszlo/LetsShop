using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace LetsShop.Authorization;

/// <summary>
/// Signs nobody in, because the application has no accounts yet. Without any way to sign in, ASP.NET Core would answer 500 and not 401.
/// </summary>
internal sealed class NoLogin(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory log, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, log, encoder)
{
    public static void Add(IServiceCollection services) =>
        services.AddAuthentication(nameof(NoLogin)).AddScheme<AuthenticationSchemeOptions, NoLogin>(nameof(NoLogin), null);

    protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());
}
