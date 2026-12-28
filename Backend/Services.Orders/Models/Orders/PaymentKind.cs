namespace LetsShop.Services.Orders.Models.Orders;

/// <summary>How an order is paid. Decided when it is placed. Stored by name, at most 10 characters.</summary>
public enum PaymentKind
{
    Stripe,

    /// <summary>By a click, without money.</summary>
    Demo
}
