using LetsShop.Common.Services.Maintenance;
using LetsShop.Services.Baskets.Models;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Baskets.Services;

/// <summary>Deletes the baskets that nobody uses any more, with their items. The key in the browser ends after the same time.</summary>
internal sealed class BasketCleanUpService(IBasketDbContext db, TimeProvider time) : ICleanUpService
{
    public string Name => "baskets";

    public Task<int> CleanUpAsync(CancellationToken cancelToken)
    {
        var limit = time.GetUtcNow().UtcDateTime - Basket.KeptFor;
        // One statement: a basket that somebody uses again in this moment is not old any more, and stays.
        return db.Baskets.Where(b => b.LastUsedAt < limit).ExecuteDeleteAsync(cancelToken);
    }
}
