namespace LetsShop.Services.Orders.Services.States;

/// <summary>Cancels the orders that nobody has paid in time, so that others can buy their goods.</summary>
public interface IExpiredOrderService
{
    /// <summary>
    /// Asks the payment of each order first. An order that is still unpaid after that, because a bank works on it or Stripe does not answer,
    /// keeps its goods, and the shop looks at it again an hour later.
    /// </summary>
    /// <remarks>
    /// Two servers can do it at the same moment, and each order is canceled once. When a server dies, the orders that it did not come to are
    /// still there for the next run of any server.
    /// </remarks>
    Task CancelExpiredAsync(CancellationToken cancelToken);
}
