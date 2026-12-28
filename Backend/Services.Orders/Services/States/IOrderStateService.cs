using LetsShop.Services.Orders.Models.History;

namespace LetsShop.Services.Orders.Services.States;

/// <summary>
/// The only place that changes the state of an order. The state before is in the condition of the update, so of all who want to change an
/// order at the same moment, on any server, one does it. With the change, and in its transaction, comes everything that belongs to it: the
/// stock, the history, the mails and the audit.
/// </summary>
/// <remarks>When the context has a transaction, a change is part of it. Otherwise it has one of its own.</remarks>
public interface IOrderStateService
{
    /// <summary>Marks an unpaid order as paid. Only for a payment that Stripe has confirmed, or that was simulated.</summary>
    /// <returns>False when the order was not unpaid any more, or when this is not its payment or not its total.</returns>
    Task<bool> PayAsync(Guid orderId, ConfirmedPayment payment, CancellationToken cancelToken);

    /// <summary>
    /// Cancels an unpaid order, and puts its goods back into stock. Only <see cref="Common.Services.Payments.IOrderPaymentService"/> calls it,
    /// after it has asked Stripe. Everybody else calls that service.
    /// </summary>
    /// <returns>False when the order was not unpaid any more, or has another payment now than the one that Stripe was asked about.</returns>
    Task<bool> CancelAsync(Guid orderId, OrderCancellation cancellation, CancellationToken cancelToken);

    /// <summary>Marks a paid order as shipped, and tells the buyer. Refused when all of its money is back or on its way.</summary>
    Task ShipAsync(Guid orderId, string? trackingNumber, Guid administratorId, CancellationToken cancelToken);

    /// <summary>Changes the tracking number of a shipped order, and tells the buyer. Does nothing when it is the same.</summary>
    Task CorrectTrackingAsync(Guid orderId, string? trackingNumber, Guid administratorId, CancellationToken cancelToken);

    /// <summary>Marks a shipped order as delivered.</summary>
    Task DeliverAsync(Guid orderId, Guid administratorId, CancellationToken cancelToken);

    /// <summary>
    /// Marks an order as refunded when the refunds that have succeeded and what a bank took are the whole total. Takes it back into the
    /// state before when they are less again. Call it at the end of a transaction that has changed the money of the order.
    /// </summary>
    /// <param name="orderId">The order.</param>
    /// <param name="actor">Who changed the money.</param>
    /// <param name="administratorId">The account, when it was an administrator.</param>
    /// <param name="cancelToken">Stops it.</param>
    /// <returns>True when the state has changed.</returns>
    Task<bool> SettleAsync(Guid orderId, OrderActor actor, Guid? administratorId, CancellationToken cancelToken);
}
