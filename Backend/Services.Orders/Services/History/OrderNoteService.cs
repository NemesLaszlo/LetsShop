using System.Globalization;
using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Saving;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.History.DTOs;
using LetsShop.Services.Orders.Services.Orders;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders.Services.History;

internal sealed class OrderNoteService(IOrdersDbContext db, IShopAuditService audit, TimeProvider time) : IOrderNoteService
{
    public async Task AddAsync(Guid orderId, AddNoteDTO note, Guid administratorId, CancellationToken cancelToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        await using var transaction = await db.BeginAsync(cancelToken);

        // A text that the shop sets at this moment comes either before all of this or after it.
        var order = await db.LockOrderAsync(orderId, cancelToken);
        if (order == null)
            throw Errors.OrderNotFound();

        var hasCleared = false;
        if (note.ClearAttentionUpTo != null)
            hasCleared = await clearAsync(orderId, note.ClearAttentionUpTo.Value, now, cancelToken);
        if (hasCleared)
            audit.Add(AuditKind.AttentionCleared, order.Number.ToString(CultureInfo.InvariantCulture));

        db.OrderEvents.Add(new()
        {
            OrderId = orderId,
            Type = hasCleared ? OrderEventType.AttentionCleared : OrderEventType.Note,
            Actor = OrderActor.Administrator,
            ActorAccountId = administratorId,
            Note = note.Text.Trim(),
            CreatedAt = now
        });
        await db.SaveChangesAsync(cancelToken);
        await transaction.CommitAsync(cancelToken);
    }

    /// <summary>Closes the texts up to the newest one that the page showed. One that came after it stays open.</summary>
    /// <returns>False when another administrator has cleared them already.</returns>
    private async Task<bool> clearAsync(Guid orderId, Guid newestId, DateTime now, CancellationToken cancelToken)
    {
        var texts = await db.OrderEvents.Where(e => e.OrderId == orderId && e.Type == OrderEventType.AttentionSet).ToArrayAsync(cancelToken);
        var newest = texts.SingleOrDefault(e => e.Id == newestId);
        if (newest == null)
            throw Errors.InvalidInput("The order has no such text that needs attention.");

        var read = texts.Where(e => e.ClosedAt == null && e.CreatedAt <= newest.CreatedAt).ToArray();
        if (read.Length == 0)
            return false;
        foreach (var text in read)
            text.ClosedAt = now;

        // The order shows the newest text that is still open.
        var left = texts.Where(e => e.ClosedAt == null).MaxBy(e => e.CreatedAt)?.Note;
        await db.Orders.Where(o => o.Id == orderId).ExecuteUpdateAsync(s => s.SetProperty(o => o.Attention, left), cancelToken);
        return true;
    }
}
