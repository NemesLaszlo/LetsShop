namespace LetsShop.Services.Orders.Models.History;

/// <summary>Who did something to an order. Stored by name, at most 20 characters.</summary>
public enum OrderActor
{
    Customer,
    Administrator,

    /// <summary>The shop itself, such as when the time to pay is over.</summary>
    Shop,
    Stripe
}
