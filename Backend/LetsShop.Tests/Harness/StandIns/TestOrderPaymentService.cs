using System.Collections.Concurrent;
using LetsShop.Common.Services.Payments;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Remembers which orders were to be canceled, and answers what a test sets. It changes no order.</summary>
public sealed class TestOrderPaymentService : IOrderPaymentService
{
    public CloseResult Answer { get; set; } = CloseResult.Closed;

    public ConcurrentQueue<(Guid OrderId, CancelReason Reason, Guid? AdministratorId)> Closed { get; } = [];

    public Task<CloseResult> CloseUnpaidAsync(Guid orderId, CancelReason reason, Guid? administratorId, CancellationToken cancelToken)
    {
        Closed.Enqueue((orderId, reason, administratorId));
        return Task.FromResult(Answer);
    }
}
