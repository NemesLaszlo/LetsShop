using LetsShop.Common.Services.Mail;
using LetsShop.Common.Services.Orders;
using LetsShop.Common.Services.Saving;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Services.Orders;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders.Services.History;

internal sealed class OrderAttentionService(IOrdersDbContext db, IShopMailService mails, TimeProvider time) : IOrderAttentionService
{
    // Every engine keeps this difference between two times.
    private static readonly TimeSpan step = TimeSpan.FromMilliseconds(1);

    public Task SetAsync(Guid orderId, string text, CancellationToken cancelToken) => setAsync(orderId, text, isOnce: false, cancelToken);

    public Task SetOnceAsync(Guid orderId, string text, CancellationToken cancelToken) => setAsync(orderId, text, isOnce: true, cancelToken);

    private async Task setAsync(Guid orderId, string text, bool isOnce, CancellationToken cancelToken)
    {
        await using var transaction = db.Database.CurrentTransaction == null ? await db.BeginAsync(cancelToken) : null;

        // Others who set a text on this order wait here, so the look after it sees what they have written.
        var order = await db.LockOrderAsync(orderId, cancelToken);
        if (order == null)
            return;

        var earlier = await db.OrderEvents.AsNoTracking().Where(e => e.OrderId == orderId && e.Type == OrderEventType.AttentionSet)
            .ToArrayAsync(cancelToken);
        var isKnown = earlier.Any(e => e.Note == text && (isOnce || e.ClosedAt == null));
        if (isKnown)
            return;

        await db.Orders.Where(o => o.Id == orderId).ExecuteUpdateAsync(s => s.SetProperty(o => o.Attention, text), cancelToken);
        db.OrderEvents.Add(new()
        {
            OrderId = orderId,
            Type = OrderEventType.AttentionSet,
            Actor = OrderActor.Shop,
            Note = text,
            CreatedAt = timeAfter(earlier)
        });
        await db.SaveChangesAsync(cancelToken);
        await mails.AddAttentionToSellerAsync(orderId, order.Number, text, order.PaymentKind == PaymentKind.Demo, cancelToken);

        if (transaction != null)
            await transaction.CommitAsync(cancelToken);
    }

    // An administrator clears everything up to the newest text on the page. The clock of a server can be behind, and a text from there would
    // seem to be older than one that came before it. It would then be cleared although nobody has read it.
    private DateTime timeAfter(OrderEvent[] earlier)
    {
        var now = time.GetUtcNow().UtcDateTime;
        if (earlier.Length == 0)
            return now;

        var next = earlier.Max(e => e.CreatedAt) + step;
        return now > next ? now : next;
    }
}
