using LetsShop.Common.Services.Orders;

namespace LetsShop.Services.Orders.Services.Orders;

/// <summary>Marks nothing yet, because nothing changes an order.</summary>
internal sealed class OrderAttentionService : IOrderAttentionService
{
    public Task SetAsync(Guid orderId, string text, CancellationToken cancelToken) => Task.CompletedTask;

    public Task SetOnceAsync(Guid orderId, string text, CancellationToken cancelToken) => Task.CompletedTask;
}
