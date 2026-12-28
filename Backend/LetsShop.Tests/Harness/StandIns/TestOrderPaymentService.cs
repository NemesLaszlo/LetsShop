using System.Collections.Concurrent;
using LetsShop.Common.Services.Payments;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Remembers which orders were to be canceled, and answers what a test sets.</summary>
public sealed class TestOrderPaymentService : IOrderPaymentService
{
    public CloseResult Answer { get; set; } = CloseResult.Closed;

    /// <summary>What happens to an order before the answer <see cref="CloseResult.Closed"/>. Nothing if a test does not say.</summary>
    public Func<Guid, Task> WhenClosed { get; set; } = _ => Task.CompletedTask;

    public ConcurrentQueue<(Guid OrderId, CancelReason Reason, Guid? AdministratorId)> Closed { get; } = [];

    public async Task<CloseResult> CloseUnpaidAsync(Guid orderId, CancelReason reason, Guid? administratorId, CancellationToken cancelToken)
    {
        Closed.Enqueue((orderId, reason, administratorId));
        if (Answer == CloseResult.Closed)
            await WhenClosed(orderId);
        return Answer;
    }
}
