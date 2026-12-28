namespace LetsShop.Services.Orders.Services.States;

/// <summary>Cancels unpaid orders for people. The payment is asked first, because the customer may be paying at this moment.</summary>
public interface IOrderCancelService
{
    /// <summary>For a customer. The order of somebody else is not found.</summary>
    Task CancelOwnAsync(Guid accountId, Guid orderId, CancellationToken cancelToken);

    /// <summary>For an administrator.</summary>
    Task CancelAsync(Guid orderId, Guid administratorId, CancellationToken cancelToken);
}
