using LetsShop.Common.Services.Payments;
using LetsShop.Services.Orders.Models.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsShop.Services.Orders.Services.States;

internal sealed class ExpiredOrderService(IOrdersDbContext db, IServiceScopeFactory scopes, TimeProvider time, ILogger<ExpiredOrderService> log)
    : IExpiredOrderService
{
    private static readonly TimeSpan nextLook = TimeSpan.FromHours(1);

    public async Task CancelExpiredAsync(CancellationToken cancelToken)
    {
        var orders = await expiredOrders().OrderBy(o => o.ReservedUntil).Select(o => new { o.Id, o.Number }).ToArrayAsync(cancelToken);
        foreach (var order in orders)
        {
            var isOver = await tryCancelAsync(order.Id, order.Number, cancelToken);
            if (!isOver)
                await postponeAsync(order.Id, cancelToken);
        }
    }

    /// <returns>False when the order is still unpaid.</returns>
    private async Task<bool> tryCancelAsync(Guid orderId, long number, CancellationToken cancelToken)
    {
        // Each order has a scope of its own. Rows that could not be saved for one order would otherwise be saved again with the next one.
        await using var scope = scopes.CreateAsyncScope();
        var payments = scope.ServiceProvider.GetRequiredService<IOrderPaymentService>();
        try
        {
            var result = await payments.CloseUnpaidAsync(orderId, CancelReason.Expired, administratorId: null, cancelToken);
            return result is CloseResult.Closed or CloseResult.NotUnpaid;
        }
        catch (Exception ex) when (!cancelToken.IsCancellationRequested)
        {
            log.LogWarning(ex, "Order {Number} was not paid in time, but it could not be canceled. It keeps its goods, and the shop tries it "
                + "again in {Wait}. If this comes for every order, check whether Stripe answers", number, nextLook);
            return false;
        }
    }

    // Without it, every run would ask Stripe about the same orders again, and a bank can take days.
    private async Task postponeAsync(Guid orderId, CancellationToken cancelToken)
    {
        var next = time.GetUtcNow().UtcDateTime + nextLook;
        await expiredOrders().Where(o => o.Id == orderId).ExecuteUpdateAsync(s => s
            .SetProperty(o => o.ReservedUntil, next)
            .SetProperty(o => o.Version, o => o.Version + 1), cancelToken);
    }

    // OrderRules.CanPay has the same border: at every moment an order can either be paid or be canceled here.
    private IQueryable<Order> expiredOrders()
    {
        var now = time.GetUtcNow().UtcDateTime;
        return db.Orders.Where(o => o.Status == OrderStatus.PendingPayment && o.ReservedUntil <= now);
    }
}
