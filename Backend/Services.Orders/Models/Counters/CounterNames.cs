namespace LetsShop.Services.Orders.Models.Counters;

/// <summary>The rows of <see cref="Counter"/>.</summary>
public static class CounterNames
{
    /// <summary>The number of the newest order.</summary>
    public const string OrderNumber = "OrderNumber";

    /// <summary>Up to when the shop knows the events of Stripe with live keys, in seconds since 1970, as Stripe writes times.</summary>
    public const string StripeListLive = "StripeListLive";

    /// <summary>The same with test keys.</summary>
    public const string StripeListTest = "StripeListTest";
}
