using System.Globalization;
using System.Threading.RateLimiting;
using LetsShop.Common.Authorization;
using LetsShop.Common.Settings;
using Microsoft.AspNetCore.RateLimiting;

namespace LetsShop;

/// <summary>How many requests a caller may send, for the names in <see cref="RateLimits"/>. Each server counts for itself.</summary>
internal static class RequestLimits
{
    public static void AddRequestLimits(this IServiceCollection services) => services.AddRateLimiter(options =>
    {
        // An order takes goods out of the stock. Without a limit, one account could empty the shop without paying.
        addPolicy(options, RateLimits.NewOrder, 10, accountOf);
        // Each of these asks Stripe, which has a limit for the whole shop.
        addPolicy(options, RateLimits.Payment, 30, accountOf);
        // A visitor has no account, and each new one makes a row in the database.
        addPolicy(options, RateLimits.BasketChange, 120, addressOf);
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests; // the default says that the server is out of order
        options.OnRejected = (rejected, _) =>
        {
            if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                rejected.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            return ValueTask.CompletedTask;
        };
    });

    private static void addPolicy(RateLimiterOptions options, string name, int requestsPerMinute, Func<HttpContext, string> callerOf) =>
        options.AddPolicy(name, context => RateLimitPartition.GetFixedWindowLimiter(callerOf(context),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = requestsPerMinute, Window = TimeSpan.FromMinutes(1) }));

    private static string accountOf(HttpContext context) => context.User.FindAccountId()?.ToString() ?? addressOf(context);

    private static string addressOf(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
