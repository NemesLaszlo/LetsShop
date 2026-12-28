namespace LetsShop.Common.Services.Maintenance;

/// <summary>
/// Names the moments at which a server could die, so that a test can stop a request there and let another server go on. It does nothing
/// in the application.
/// </summary>
/// <remarks>
/// A point stands behind each step after which something is half done: a payment that Stripe has and the database does not know, a
/// transaction before its commit.
/// </remarks>
public interface ICrashPointService
{
    /// <param name="point">A constant of the feature, such as <c>refund: sent</c>.</param>
    Task ReachedAsync(string point);
}
