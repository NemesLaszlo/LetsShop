namespace LetsShop.Services.Orders.Models.Orders;

/// <summary>Where an order is. Stored by name, at most 20 characters.</summary>
public enum OrderStatus
{
    /// <summary>It holds its goods until it is paid or its time is over.</summary>
    PendingPayment,
    Paid,
    Shipped,
    Delivered,

    /// <summary>It was never paid, and its goods are in stock again. It never becomes anything else, even when a payment arrives late.</summary>
    Canceled,

    /// <summary>All of its money went back. The goods are not in stock again; an administrator does that when they arrive.</summary>
    Refunded
}
