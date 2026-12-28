namespace LetsShop.Common.Services.Orders;

/// <summary>Marks an order as one that a person has to look at.</summary>
/// <remarks>
/// Each text is told once: while it is open on the order, setting it again changes nothing. A new one gets an entry in the history of the
/// order and a mail to the seller.
/// </remarks>
public interface IOrderAttentionService
{
    /// <summary>How long a text can be.</summary>
    const int TextLength = 200;

    /// <summary>For something that has just changed, such as a refund that failed. Call it in the transaction of that change.</summary>
    /// <param name="orderId">The order.</param>
    /// <param name="text">What to look at, at most <see cref="TextLength"/> characters. Nothing about the customer: it goes into a mail.</param>
    /// <param name="cancelToken">Stops it.</param>
    Task SetAsync(Guid orderId, string text, CancellationToken cancelToken);

    /// <summary>
    /// For something that every look at Stripe finds again, such as a payment of another amount. Does nothing when the order ever had this
    /// text, so one that an administrator has cleared does not come back.
    /// </summary>
    /// <inheritdoc cref="SetAsync"/>
    Task SetOnceAsync(Guid orderId, string text, CancellationToken cancelToken);
}
