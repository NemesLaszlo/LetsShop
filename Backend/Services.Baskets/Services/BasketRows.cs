using LetsShop.Common.Services.Saving;
using LetsShop.Services.Baskets.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Baskets.Services;

/// <summary>How everybody who changes a basket takes its row, also the checkout.</summary>
public static class BasketRows
{
    /// <summary>
    /// Writes when the basket was used. In a transaction, every other change of this basket then waits until its end: so two tabs cannot
    /// both put in the last product that fits, and nothing is read that another request is about to change.
    /// </summary>
    /// <returns>False when the basket is gone: it was added to that of an account, or nobody had used it for too long.</returns>
    public static async Task<bool> UseAsync(this IBasketDbContext db, Guid basketId, DateTime now, CancellationToken cancelToken) =>
        await db.Baskets.Where(b => b.Id == basketId).ExecuteUpdateAsync(s => s.SetProperty(b => b.LastUsedAt, now), cancelToken) == 1;

    /// <summary>
    /// The basket of an account, which is made if there is none. Call it outside a transaction: after a refused insert, PostgreSQL takes
    /// no other statement in the same one.
    /// </summary>
    public static async Task<Guid> OfAccountAsync(this IBasketDbContext db, Guid accountId, DateTime now, CancellationToken cancelToken)
    {
        while (true)
        {
            if (await db.Baskets.Where(b => b.AccountId == accountId).Select(b => (Guid?)b.Id).SingleOrDefaultAsync(cancelToken) is { } id)
                return id;
            var basket = new Basket { AccountId = accountId, LastUsedAt = now };
            db.Baskets.Add(basket);
            if (await db.TrySaveAsync(() => db.Baskets.AnyAsync(b => b.AccountId == accountId, cancelToken), cancelToken))
                return basket.Id;
            db.Baskets.Entry(basket).State = EntityState.Detached; // another request made it at the same moment, so look for that one
        }
    }
}
