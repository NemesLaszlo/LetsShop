using System.Collections.Concurrent;
using LetsShop.Common.Services.Payments;
using LetsShop.Services.Payments.Services.Flow;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Stands in front of the real payments: remembers which orders were to be canceled, and answers for them when a test says so.</summary>
public sealed class TestOrderPayments
{
    /// <summary>The answer for an order. Null asks the real payments, and an exception is a Stripe that does not answer.</summary>
    public Func<Guid, CloseResult?> Answer { get; set; } = _ => null;

    public ConcurrentQueue<(Guid OrderId, CancelReason Reason, Guid? AdministratorId)> Closed { get; } = [];

    public void Add(IServiceCollection services) =>
        services.AddScoped<IOrderPaymentService>(s => new Payments(this, ActivatorUtilities.CreateInstance<OrderPaymentService>(s)));

    private sealed class Payments(TestOrderPayments test, IOrderPaymentService real) : IOrderPaymentService
    {
        public async Task<CloseResult> CloseUnpaidAsync(Guid orderId, CancelReason reason, Guid? administratorId, CancellationToken cancelToken)
        {
            test.Closed.Enqueue((orderId, reason, administratorId));
            return test.Answer(orderId) ?? await real.CloseUnpaidAsync(orderId, reason, administratorId, cancelToken);
        }
    }
}
