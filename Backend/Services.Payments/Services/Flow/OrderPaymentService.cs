using LetsShop.Common;
using LetsShop.Common.Services.Payments;
using LetsShop.Services.Orders;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Services.States;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Payments.Services.Flow;

/// <summary>Closes orders for which nobody has opened the payment form. For the others it would have to ask Stripe, which it cannot do yet.</summary>
internal sealed class OrderPaymentService(IOrdersDbContext db, IOrderStateService states) : IOrderPaymentService
{
    public async Task<CloseResult> CloseUnpaidAsync(Guid orderId, CancelReason reason, Guid? administratorId, CancellationToken cancelToken)
    {
        var order = await readAsync(orderId, cancelToken);
        while (order.Status == OrderStatus.PendingPayment)
        {
            if (order.PaymentIntentId != null)
                throw Errors.NotBuiltYet();

            var isCanceled = await states.CancelAsync(orderId, new(reason, order.PaymentIntentId, administratorId), cancelToken);
            if (isCanceled)
                return CloseResult.Closed;

            // Somebody has changed the order since the look: it is paid or canceled now, or it has got its one payment.
            order = await readAsync(orderId, cancelToken);
        }
        return CloseResult.NotUnpaid;
    }

    private async Task<Order> readAsync(Guid orderId, CancellationToken cancelToken)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == orderId, cancelToken);
        if (order == null)
            throw Errors.OrderNotFound();
        return order;
    }
}
