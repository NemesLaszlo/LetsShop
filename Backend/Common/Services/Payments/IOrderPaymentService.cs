namespace LetsShop.Common.Services.Payments;

/// <summary>What orders need from payments.</summary>
public interface IOrderPaymentService
{
    /// <summary>
    /// Cancels an unpaid order, and puts its goods back into stock. This is the only way to cancel one: Stripe is asked first, because the
    /// customer may be paying at this moment. Call it outside a transaction.
    /// </summary>
    /// <param name="orderId">The order.</param>
    /// <param name="reason">Why it is closed.</param>
    /// <param name="administratorId">The account, with the reason <see cref="CancelReason.Administrator"/>.</param>
    /// <param name="cancelToken">Stops it. What Stripe has done already is found at the next look.</param>
    /// <exception cref="CommonLibraries.AppException"><see cref="ErrorCode.PaymentUnavailable"/>: Stripe does not answer.</exception>
    Task<CloseResult> CloseUnpaidAsync(Guid orderId, CancelReason reason, Guid? administratorId, CancellationToken cancelToken);
}
