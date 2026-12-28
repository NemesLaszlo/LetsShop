using System.Globalization;
using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Mail;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Services.Saving;
using LetsShop.Services.Catalog;
using LetsShop.Services.Catalog.Services.Products;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Refunds;
using LetsShop.Services.Orders.Services.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LetsShop.Services.Orders.Services.States;

internal sealed class OrderStateService(IOrdersDbContext db, ICatalogDbContext catalog, IShopMailService mails, IShopAuditService audit,
    TimeProvider time) : IOrderStateService
{
    private DateTime now => time.GetUtcNow().UtcDateTime;

    public async Task<bool> PayAsync(Guid orderId, ConfirmedPayment payment, CancellationToken cancelToken)
    {
        var paidAt = now;
        await using var transaction = await beginAsync(cancelToken);

        // The payment, the amount and the currency are compared here too, so that no mistake elsewhere can make an order paid.
        var unpaid = db.Orders.Where(o => o.Id == orderId && o.Status == OrderStatus.PendingPayment
            && o.PaymentIntentId == payment.PaymentIntentId && o.Total == payment.Amount && o.Currency == payment.Currency);
        if (payment.IsSimulated)
            unpaid = unpaid.Where(o => o.PaymentKind == PaymentKind.Demo);
        var changed = await unpaid.ExecuteUpdateAsync(s => s
            .SetProperty(o => o.Status, OrderStatus.Paid)
            .SetProperty(o => o.PaidAt, paidAt)
            .SetProperty(o => o.ReservedUntil, (DateTime?)null)
            .SetProperty(o => o.IsPaymentProcessing, false)
            .SetProperty(o => o.PaymentError, (string?)null)
            .SetProperty(o => o.Version, o => o.Version + 1), cancelToken);
        if (changed == 0)
            return false;

        var order = await readAsync(orderId, cancelToken);
        addHistory(order, OrderEventType.Paid, payment.IsSimulated ? OrderActor.Customer : OrderActor.Stripe, paidAt);
        await mails.AddOrderPaidAsync(order.ToMail(), cancelToken);
        await mails.AddNewOrderToSellerAsync(order.ToMail(), cancelToken);

        await saveAsync(transaction, cancelToken);
        return true;
    }

    public async Task<bool> CancelAsync(Guid orderId, OrderCancellation cancellation, CancellationToken cancelToken)
    {
        var canceledAt = now;
        await using var transaction = await beginAsync(cancelToken);

        // With the payment in the condition, an order that has got one since Stripe was asked is not canceled.
        var changed = await db.Orders
            .Where(o => o.Id == orderId && o.Status == OrderStatus.PendingPayment && o.PaymentIntentId == cancellation.PaymentIntentId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.Canceled)
                .SetProperty(o => o.CancelReason, cancellation.Reason)
                .SetProperty(o => o.CanceledAt, canceledAt)
                .SetProperty(o => o.ReservedUntil, (DateTime?)null)
                .SetProperty(o => o.IsPaymentProcessing, false)
                .SetProperty(o => o.Version, o => o.Version + 1), cancelToken);
        if (changed == 0)
            return false;

        // Only the request that has changed the order comes here, so the goods come back once.
        var order = await readAsync(orderId, cancelToken);
        await catalog.GiveStockBackAsync(order.Items.Select(i => (i.ProductId, i.Quantity)), canceledAt, cancelToken);

        addHistory(order, OrderEventType.Canceled, CancelReasons.ActorOf(cancellation.Reason), canceledAt, CancelReasons.NoteOf(cancellation.Reason),
            cancellation.AdministratorId);
        if (cancellation.Reason == CancelReason.Administrator)
            addAudit(AuditKind.OrderCanceled, order);
        if (cancellation.Reason == CancelReason.Expired && !cancellation.HasPaidOtherAmount)
            await mails.AddOrderExpiredAsync(order.ToMail(), cancelToken);

        await saveAsync(transaction, cancelToken);
        return true;
    }

    public async Task ShipAsync(Guid orderId, string? trackingNumber, Guid administratorId, CancellationToken cancelToken)
    {
        var shippedAt = now;
        var number = tidy(trackingNumber);
        await using var transaction = await beginAsync(cancelToken);

        // A refund that is on its way counts already, although the state only changes when it has succeeded.
        var changed = await db.Orders
            .Where(o => o.Id == orderId && o.Status == OrderStatus.Paid && o.RefundedAmount + o.LostAmount < o.Total)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.Shipped)
                .SetProperty(o => o.ShippedAt, shippedAt)
                .SetProperty(o => o.TrackingNumber, number)
                .SetProperty(o => o.Version, o => o.Version + 1), cancelToken);
        if (changed == 0)
            throw await findRefusalAsync(orderId, cancelToken);

        var order = await readAsync(orderId, cancelToken);
        addHistory(order, OrderEventType.Shipped, OrderActor.Administrator, shippedAt, number, administratorId);
        addAudit(AuditKind.OrderShipped, order, new AuditedChange(nameof(Order.TrackingNumber), null, number));
        await mails.AddOrderShippedAsync(order.ToMail(), number, cancelToken);

        await saveAsync(transaction, cancelToken);
    }

    public async Task CorrectTrackingAsync(Guid orderId, string? trackingNumber, Guid administratorId, CancellationToken cancelToken)
    {
        var correctedAt = now;
        var number = tidy(trackingNumber);
        await using var transaction = await beginAsync(cancelToken);

        var before = await db.LockOrderAsync(orderId, cancelToken);
        if (before == null)
            throw Errors.OrderNotFound();
        if (before.Status != OrderStatus.Shipped)
            throw Errors.OrderWrongStatus();
        // The buyer would get the same mail again, for example after a second click.
        if (before.TrackingNumber == number)
            return;

        await db.Orders.Where(o => o.Id == orderId).ExecuteUpdateAsync(s => s.SetProperty(o => o.TrackingNumber, number), cancelToken);

        var order = await readAsync(orderId, cancelToken);
        addHistory(order, OrderEventType.TrackingCorrected, OrderActor.Administrator, correctedAt, number, administratorId);
        addAudit(AuditKind.TrackingCorrected, order, new AuditedChange(nameof(Order.TrackingNumber), before.TrackingNumber, number));
        await mails.AddOrderShippedAsync(order.ToMail(), number, cancelToken);

        await saveAsync(transaction, cancelToken);
    }

    public async Task DeliverAsync(Guid orderId, Guid administratorId, CancellationToken cancelToken)
    {
        var deliveredAt = now;
        await using var transaction = await beginAsync(cancelToken);

        var changed = await db.Orders.Where(o => o.Id == orderId && o.Status == OrderStatus.Shipped)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.Delivered)
                .SetProperty(o => o.DeliveredAt, deliveredAt)
                .SetProperty(o => o.Version, o => o.Version + 1), cancelToken);
        if (changed == 0)
            throw await findRefusalAsync(orderId, cancelToken);

        var order = await readAsync(orderId, cancelToken);
        addHistory(order, OrderEventType.Delivered, OrderActor.Administrator, deliveredAt, note: null, administratorId);
        addAudit(AuditKind.OrderDelivered, order);

        await saveAsync(transaction, cancelToken);
    }

    public async Task<bool> SettleAsync(Guid orderId, OrderActor actor, Guid? administratorId, CancellationToken cancelToken)
    {
        // Without a transaction, a refund could fail between the look at the refunds and the change of the order.
        if (db.Database.CurrentTransaction == null)
            throw new InvalidOperationException("The state follows the money in the transaction that changes the money, and there is none.");

        var order = await db.LockOrderAsync(orderId, cancelToken);
        if (order == null)
            throw Errors.OrderNotFound();
        if (order.Status is OrderStatus.PendingPayment or OrderStatus.Canceled)
            return false;

        var paidBack = await db.Refunds.Where(r => r.OrderId == orderId && r.Status == RefundStatus.Succeeded).SumAsync(r => r.Amount, cancelToken);
        var isAllBack = paidBack + order.LostAmount >= order.Total;
        var status = isAllBack ? OrderStatus.Refunded : howFarItCame(order);
        if (status == order.Status)
            return false;

        await db.Orders.Where(o => o.Id == orderId && o.Status == order.Status)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, status), cancelToken);
        addHistory(order, isAllBack ? OrderEventType.Refunded : OrderEventType.RefundedUndone, actor, now, note: null, administratorId);
        await db.SaveChangesAsync(cancelToken);
        return true;
    }

    // The dates stay when an order is refunded.
    private static OrderStatus howFarItCame(Order order)
    {
        if (order.DeliveredAt != null)
            return OrderStatus.Delivered;
        return order.ShippedAt != null ? OrderStatus.Shipped : OrderStatus.Paid;
    }

    /// <summary>Begins a transaction. Null when the caller has one already: the change is then a part of it.</summary>
    private async Task<IDbContextTransaction?> beginAsync(CancellationToken cancelToken) =>
        db.Database.CurrentTransaction == null ? await db.BeginAsync(cancelToken) : null;

    private async Task saveAsync(IDbContextTransaction? transaction, CancellationToken cancelToken)
    {
        await db.SaveChangesAsync(cancelToken);
        if (transaction != null)
            await transaction.CommitAsync(cancelToken);
    }

    private Task<Order> readAsync(Guid orderId, CancellationToken cancelToken) =>
        db.Orders.AsNoTracking().Include(o => o.Items).SingleAsync(o => o.Id == orderId, cancelToken);

    private void addHistory(Order order, OrderEventType type, OrderActor actor, DateTime at, string? note = null, Guid? administratorId = null) =>
        db.OrderEvents.Add(new()
        {
            OrderId = order.Id,
            Type = type,
            Actor = actor,
            CreatedAt = at,
            Note = note,
            ActorAccountId = administratorId
        });

    private void addAudit(AuditKind kind, Order order, params AuditedChange[] changes) =>
        audit.Add(kind, order.Number.ToString(CultureInfo.InvariantCulture), changes);

    private async Task<Exception> findRefusalAsync(Guid orderId, CancellationToken cancelToken)
    {
        var exists = await db.Orders.AnyAsync(o => o.Id == orderId, cancelToken);
        return exists ? Errors.OrderWrongStatus() : Errors.OrderNotFound();
    }

    private static string? tidy(string? trackingNumber) => string.IsNullOrWhiteSpace(trackingNumber) ? null : trackingNumber.Trim();
}
