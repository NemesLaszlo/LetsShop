using System.Data;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Services.Baskets.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Baskets.Services;

internal sealed class BasketMergeService(IBasketDbContext db, IGuestKeyService guestKey, ICrashPointService crashPoints, TimeProvider time)
    : IBasketMergeService
{
    /// <summary>The items have moved, and nothing is committed yet.</summary>
    internal const string ItemsMoved = "basket merge: items moved";

    public async Task MergeAsync(Guid accountId, CancellationToken cancelToken)
    {
        if (guestKey.FindHash() is not { } hash)
            return;
        if (await db.Baskets.Where(b => b.GuestKeyHash == hash).Select(b => (Guid?)b.Id).SingleOrDefaultAsync(cancelToken) is { } guestId)
            while (!await tryMergeAsync(guestId, accountId, cancelToken))
            {
            }
        // Last. When something failed above, the next request tries again.
        guestKey.Forget();
    }

    /// <returns>False when the basket of the account was deleted in this moment, because nobody had used it for too long.</returns>
    private async Task<bool> tryMergeAsync(Guid guestId, Guid accountId, CancellationToken cancelToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var ownId = await db.OfAccountAsync(accountId, now, cancelToken);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
        // Always the basket of the visitor first. A second request waits here, and then the basket is gone.
        if (!await db.UseAsync(guestId, now, cancelToken))
            return true;
        if (!await db.UseAsync(ownId, now, cancelToken))
            return false;
        await moveItemsAsync(guestId, ownId, cancelToken);
        await crashPoints.ReachedAsync(ItemsMoved);
        // With what is left in it.
        await db.Baskets.Where(b => b.Id == guestId).ExecuteDeleteAsync(cancelToken);
        await transaction.CommitAsync(cancelToken);
        return true;
    }

    private async Task moveItemsAsync(Guid guestId, Guid ownId, CancellationToken cancelToken)
    {
        var items = await db.BasketItems.AsNoTracking().Where(i => i.BasketId == guestId || i.BasketId == ownId).ToArrayAsync(cancelToken);
        var own = items.Where(i => i.BasketId == ownId).ToDictionary(i => i.ProductId);
        var room = Basket.MaxProducts - own.Count;
        // The stock does not matter here: the basket says what is sold out, and the customer decides. What was put in last is left out
        // when there is no room for everything.
        foreach (var item in items.Where(i => i.BasketId == guestId).OrderBy(i => i.Id))
        {
            if (own.TryGetValue(item.ProductId, out var same))
            {
                var quantity = Math.Min(same.Quantity + item.Quantity, BasketItem.MaxQuantity);
                await db.BasketItems.Where(i => i.Id == same.Id).ExecuteUpdateAsync(s => s.SetProperty(i => i.Quantity, quantity), cancelToken);
            }
            else if (room-- > 0)
                await db.BasketItems.Where(i => i.Id == item.Id).ExecuteUpdateAsync(s => s.SetProperty(i => i.BasketId, ownId), cancelToken);
        }
    }
}
