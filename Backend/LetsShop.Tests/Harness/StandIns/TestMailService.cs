using LetsShop.Common.Services.Mail;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Remembers the mails about orders as one line each, such as <c>paid 100001</c>.</summary>
public sealed class TestMailService : IShopMailService
{
    private readonly List<string> _mails = [];

    public bool IsEnabled { get; set; } = true;

    public IReadOnlyList<string> Mails
    {
        get
        {
            lock (_mails)
                return [.. _mails];
        }
    }

    public Task AddOrderPaidAsync(OrderMail order, CancellationToken cancelToken) => addAsync($"paid {order.Number}");

    public Task AddOrderExpiredAsync(OrderMail order, CancellationToken cancelToken) => addAsync($"expired {order.Number}");

    public Task AddOrderShippedAsync(OrderMail order, string? trackingNumber, CancellationToken cancelToken) =>
        addAsync($"shipped {order.Number} {trackingNumber}".TrimEnd());

    public Task AddMoneyPaidBackAsync(OrderMail order, long amount, CancellationToken cancelToken) => addAsync($"paid back {order.Number} {amount}");

    public Task AddNewOrderToSellerAsync(OrderMail order, CancellationToken cancelToken) => addAsync($"seller: new order {order.Number}");

    public Task AddAttentionToSellerAsync(Guid orderId, long number, string text, bool isDemo, CancellationToken cancelToken) =>
        addAsync($"seller: {number} {text}");

    private Task addAsync(string mail)
    {
        lock (_mails)
            _mails.Add(mail);
        return Task.CompletedTask;
    }
}
