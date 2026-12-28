using LetsShop.Services.Orders.Models.Orders;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders.Services.Orders;

internal static class OrderLock
{
    /// <summary>
    /// Holds the row of an order until the transaction ends, and reads it. Everybody else who changes this order waits meanwhile. Call it
    /// first in the transaction, see "Order of the locks" in Backend/CLAUDE.md.
    /// </summary>
    /// <returns>The order without its items. Null when there is none.</returns>
    public static async Task<Order?> LockOrderAsync(this IOrdersDbContext db, Guid orderId, CancellationToken cancelToken)
    {
        // An update is the only lock that all four engines have.
        await db.Orders.Where(o => o.Id == orderId)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Version, o => o.Version + 1), cancelToken);

        return await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == orderId, cancelToken);
    }
}
