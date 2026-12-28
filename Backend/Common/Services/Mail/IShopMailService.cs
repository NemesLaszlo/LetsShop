using LetsShop.Common.Settings;

namespace LetsShop.Common.Services.Mail;

/// <summary>
/// Writes the mails about orders. They are saved in the transaction of the caller, who needs to have one, and sent afterwards, so a change
/// that is rolled back sends none. Without a mail server nothing is written.
/// </summary>
public interface IShopMailService
{
    /// <summary>False when no mail server is set. Pages that promise a mail say so then.</summary>
    bool IsEnabled { get; }

    /// <summary>To the buyer: the order is paid.</summary>
    Task AddOrderPaidAsync(OrderMail order, CancellationToken cancelToken);

    /// <summary>To the buyer: the order was not paid in time. It also says not to pay a voucher of this order any more.</summary>
    Task AddOrderExpiredAsync(OrderMail order, CancellationToken cancelToken);

    /// <summary>To the buyer: the order is on its way. Also when the tracking number was corrected.</summary>
    /// <param name="order">The order.</param>
    /// <param name="trackingNumber">Null when there is none.</param>
    /// <param name="cancelToken">Stops it.</param>
    Task AddOrderShippedAsync(OrderMail order, string? trackingNumber, CancellationToken cancelToken);

    /// <summary>To the buyer: money was paid back.</summary>
    /// <param name="order">The order.</param>
    /// <param name="amount">How much, in the smallest unit of the currency.</param>
    /// <param name="cancelToken">Stops it.</param>
    Task AddMoneyPaidBackAsync(OrderMail order, long amount, CancellationToken cancelToken);

    /// <summary>To <see cref="ShopSettings.SellerEmail"/>, when it is set: there is a new paid order.</summary>
    Task AddNewOrderToSellerAsync(OrderMail order, CancellationToken cancelToken);

    /// <summary>To <see cref="ShopSettings.SellerEmail"/>, when it is set: somebody has to look at an order. Without the name of the buyer.</summary>
    /// <param name="orderId">The order.</param>
    /// <param name="number">Its number.</param>
    /// <param name="text">What to look at.</param>
    /// <param name="isDemo">The payment of the order is simulated.</param>
    /// <param name="cancelToken">Stops it.</param>
    Task AddAttentionToSellerAsync(Guid orderId, long number, string text, bool isDemo, CancellationToken cancelToken);
}
