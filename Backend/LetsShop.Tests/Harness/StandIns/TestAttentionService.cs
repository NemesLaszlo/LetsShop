using LetsShop.Common.Services.Orders;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Remembers what somebody has to look at.</summary>
public sealed class TestAttentionService : IOrderAttentionService
{
    private readonly List<(Guid OrderId, string Text, bool IsOnce)> _texts = [];

    public IReadOnlyList<(Guid OrderId, string Text, bool IsOnce)> Texts
    {
        get
        {
            lock (_texts)
                return [.. _texts];
        }
    }

    public Task SetAsync(Guid orderId, string text, CancellationToken cancelToken) => addAsync(orderId, text, false);

    public Task SetOnceAsync(Guid orderId, string text, CancellationToken cancelToken) => addAsync(orderId, text, true);

    private Task addAsync(Guid orderId, string text, bool isOnce)
    {
        lock (_texts)
            _texts.Add((orderId, text, isOnce));
        return Task.CompletedTask;
    }
}
