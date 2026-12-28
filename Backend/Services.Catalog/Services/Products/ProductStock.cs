using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Catalog.Services.Products;

/// <summary>How orders change the stock.</summary>
/// <remarks>
/// Always in the order of the ids. If one checkout took the gloves first and another one the hat, each could wait for what the other has,
/// and the database would end one of them. "Order of the locks" in Backend/CLAUDE.md says what comes before and after the products.
/// </remarks>
public static class ProductStock
{
    /// <summary>
    /// Takes products out of the stock. The conditions are in the update, so of two buyers of the last one, on two servers, one gets it.
    /// Call it in a transaction, and roll that back when a product is missing.
    /// </summary>
    /// <param name="db">The tables.</param>
    /// <param name="products">Each product once, with the price at which it is sold: somebody may have changed it a moment ago.</param>
    /// <param name="now">The time.</param>
    /// <param name="cancelToken">Stops it.</param>
    /// <returns>The first product of which there are not enough, or that has another price or is switched off now. Null: all are taken.</returns>
    public static async Task<Guid?> TakeStockAsync(this ICatalogDbContext db, IEnumerable<(Guid Id, int Quantity, long Price)> products, DateTime now,
        CancellationToken cancelToken)
    {
        foreach (var (id, quantity, price) in products.OrderBy(p => p.Id)) // here, because each engine orders ids in its own way
        {
            var taken = await db.Products.Where(p => p.Id == id && p.IsActive && p.Price == price && p.Stock >= quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - quantity).SetProperty(p => p.UpdatedAt, now), cancelToken);
            if (taken == 0)
                return id;
        }
        return null;
    }
    /// <summary>
    /// Puts products back into stock that an order had taken. Call it in the transaction of the change that ends the order, so that they come
    /// back once. A product that was switched off meanwhile gets its goods too. None can be missing: an order keeps its products from being
    /// deleted.
    /// </summary>
    public static async Task GiveStockBackAsync(this ICatalogDbContext db, IEnumerable<(Guid Id, int Quantity)> products, DateTime now,
        CancellationToken cancelToken)
    {
        foreach (var (id, quantity) in products.OrderBy(p => p.Id))
        {
            // Somebody may have typed the largest number for something that never runs out. A number above it is an error of the database, and
            // then the order could never be canceled.
            var most = int.MaxValue - quantity;
            await db.Products.Where(p => p.Id == id).ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Stock, p => p.Stock <= most ? p.Stock + quantity : int.MaxValue).SetProperty(p => p.UpdatedAt, now), cancelToken);
        }
    }
}
