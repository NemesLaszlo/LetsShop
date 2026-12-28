using LetsShop.Common;
using LetsShop.Common.Services.Payments;

namespace LetsShop.Services.Payments.Services.Flow;

/// <summary>Refuses, because the shop cannot ask Stripe yet.</summary>
internal sealed class OrderPaymentService : IOrderPaymentService
{
    public Task<CloseResult> CloseUnpaidAsync(Guid orderId, CancelReason reason, Guid? administratorId, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();
}
