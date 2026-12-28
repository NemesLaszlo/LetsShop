namespace LetsShop.Common.Settings;

/// <summary>
/// The names of the limits for <c>[EnableRateLimiting(RateLimits.NewOrder)]</c>. The host knows how many requests each one lets through.
/// </summary>
public static class RateLimits
{
    /// <summary>Placing an order: it takes goods out of the stock and holds them.</summary>
    public const string NewOrder = "new-order";

    /// <summary>What asks Stripe for a customer.</summary>
    public const string Payment = "payment";

    /// <summary>Changing a basket, which works without a login.</summary>
    public const string BasketChange = "basket-change";
}
