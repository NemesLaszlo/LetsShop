using LetsShop.Common;
using LetsShop.Common.Services.Payments;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders.Services.States;

internal sealed class OrderCancelService(IOrdersDbContext db, IOrderPaymentService payments) : IOrderCancelService
{
    public async Task CancelOwnAsync(Guid accountId, Guid orderId, CancellationToken cancelToken)
    {
        var isOwn = await db.Orders.AnyAsync(o => o.Id == orderId && o.AccountId == accountId, cancelToken);
        if (!isOwn)
            throw Errors.OrderNotFound();

        await closeAsync(orderId, CancelReason.Customer, administratorId: null, cancelToken);
    }

    public Task CancelAsync(Guid orderId, Guid administratorId, CancellationToken cancelToken) =>
        closeAsync(orderId, CancelReason.Administrator, administratorId, cancelToken);

    private async Task closeAsync(Guid orderId, CancelReason reason, Guid? administratorId, CancellationToken cancelToken)
    {
        var result = await payments.CloseUnpaidAsync(orderId, reason, administratorId, cancelToken);
        switch (result)
        {
            case CloseResult.NotUnpaid:
                throw Errors.OrderWrongStatus();
            case CloseResult.PaymentInProgress:
                throw Errors.PaymentInProgress();
            case CloseResult.OtherMode:
                throw Errors.OrderOfOtherMode();
        }
    }
}
