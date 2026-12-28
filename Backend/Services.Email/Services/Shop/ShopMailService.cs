using LetsShop.Common.Services.Mail;

namespace LetsShop.Services.Email.Services.Shop;

/// <summary>Writes nothing yet, because nothing sends the mails that wait.</summary>
internal sealed class ShopMailService(IEmailSender sender) : IShopMailService
{
    public bool IsEnabled => sender.IsEnabled;

    public Task AddOrderPaidAsync(OrderMail order, CancellationToken cancelToken) => Task.CompletedTask;

    public Task AddOrderExpiredAsync(OrderMail order, CancellationToken cancelToken) => Task.CompletedTask;

    public Task AddOrderShippedAsync(OrderMail order, string? trackingNumber, CancellationToken cancelToken) => Task.CompletedTask;

    public Task AddMoneyPaidBackAsync(OrderMail order, long amount, CancellationToken cancelToken) => Task.CompletedTask;

    public Task AddNewOrderToSellerAsync(OrderMail order, CancellationToken cancelToken) => Task.CompletedTask;

    public Task AddAttentionToSellerAsync(Guid orderId, long number, string text, CancellationToken cancelToken) => Task.CompletedTask;
}
