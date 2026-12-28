using System.Data;
using LetsShop.Common;
using LetsShop.Common.Services.Amounts;
using LetsShop.Services.Baskets.Models;
using LetsShop.Services.Baskets.Models.DTOs;
using LetsShop.Services.Catalog;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Baskets.Services;

internal sealed class BasketService(IBasketDbContext db, ICatalogDbContext catalog, IBasketMergeService merge, IGuestKeyService guestKey,
    TimeProvider time) : IBasketService
{
    // Every page asks for the count in its bar. Without this, each of them would write.
    private static readonly TimeSpan usedAgainAfter = TimeSpan.FromHours(1);

    public async Task<BasketDTO> GetAsync(Guid? accountId, CancellationToken cancelToken)
    {
        await mergeAsync(accountId, cancelToken);
        if (findOwn(accountId) is not { } own)
            return await readAsync(null, cancelToken);
        var basket = await own.Select(b => new { b.Id, b.LastUsedAt }).SingleOrDefaultAsync(cancelToken);
        var now = time.GetUtcNow().UtcDateTime;
        if (basket != null && basket.LastUsedAt <= now - usedAgainAfter && await db.UseAsync(basket.Id, now, cancelToken) && accountId == null)
            guestKey.Keep();
        return await readAsync(basket?.Id, cancelToken);
    }

    public Task<BasketDTO> AddAsync(Guid? accountId, Guid productId, int quantity, CancellationToken cancelToken) =>
        putAsync(accountId, productId, before => Math.Min(before + quantity, BasketItem.MaxQuantity), cancelToken);

    public Task<BasketDTO> SetQuantityAsync(Guid? accountId, Guid productId, int quantity, CancellationToken cancelToken) => quantity == 0
        ? RemoveAsync(accountId, productId, cancelToken)
        : putAsync(accountId, productId, _ => quantity, cancelToken);

    public Task<BasketDTO> RemoveAsync(Guid? accountId, Guid productId, CancellationToken cancelToken) => changeAsync(accountId, false,
        basketId => db.BasketItems.Where(i => i.BasketId == basketId && i.ProductId == productId).ExecuteDeleteAsync(cancelToken), cancelToken);

    public Task<BasketDTO> ClearAsync(Guid? accountId, CancellationToken cancelToken) => changeAsync(accountId, false,
        basketId => db.BasketItems.Where(i => i.BasketId == basketId).ExecuteDeleteAsync(cancelToken), cancelToken);

    private async Task<BasketDTO> putAsync(Guid? accountId, Guid productId, Func<int, int> quantityAfter, CancellationToken cancelToken)
    {
        var stock = await catalog.Products.Where(p => p.Id == productId && p.IsActive).Select(p => (int?)p.Stock).SingleOrDefaultAsync(cancelToken)
            ?? throw Errors.ProductNotFound();
        return await changeAsync(accountId, true, async basketId =>
        {
            var items = db.BasketItems.Where(i => i.BasketId == basketId);
            var before = await items.Where(i => i.ProductId == productId).Select(i => (int?)i.Quantity).SingleOrDefaultAsync(cancelToken);
            var quantity = quantityAfter(before ?? 0);
            if (quantity > stock)
                throw Errors.NotEnoughStock(productId, stock);
            if (before != null)
            {
                await items.Where(i => i.ProductId == productId).ExecuteUpdateAsync(s => s.SetProperty(i => i.Quantity, quantity), cancelToken);
                return;
            }
            if (await items.CountAsync(cancelToken) >= Basket.MaxProducts)
                throw Errors.BasketFull();
            db.BasketItems.Add(new() { BasketId = basketId, ProductId = productId, Quantity = quantity });
            await db.SaveChangesAsync(cancelToken);
        }, cancelToken);
    }

    /// <summary>Changes the basket while every other change of it waits.</summary>
    /// <param name="accountId">Null for a visitor.</param>
    /// <param name="create">Whether to make a basket if there is none.</param>
    /// <param name="change">Gets the id of the basket. When it throws, nothing has changed.</param>
    /// <param name="cancelToken">Ends the work.</param>
    private async Task<BasketDTO> changeAsync(Guid? accountId, bool create, Func<Guid, Task> change, CancellationToken cancelToken)
    {
        await mergeAsync(accountId, cancelToken);
        while (true)
        {
            var now = time.GetUtcNow().UtcDateTime;
            var id = findOwn(accountId) is { } own ? await own.Select(b => (Guid?)b.Id).SingleOrDefaultAsync(cancelToken) : null;
            if (id == null && !create)
                return await readAsync(null, cancelToken);
            if (id == null && accountId != null)
                id = await db.OfAccountAsync(accountId.Value, now, cancelToken);
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
            string? newKey = null;
            if (id == null)
                // In the transaction: a visitor whose first product is sold out gets no row and no cookie.
                (id, newKey) = await createForGuestAsync(now, cancelToken);
            else if (!await db.UseAsync(id.Value, now, cancelToken))
                continue; // It was deleted in this moment. Look again.
            await change(id.Value);
            await transaction.CommitAsync(cancelToken);
            if (accountId == null)
                guestKey.Keep(newKey);
            return await readAsync(id, cancelToken);
        }
    }

    // Always with a new key. One that the browser sent and that nobody has is from a basket that was deleted or belongs to an account now.
    private async Task<(Guid Id, string Key)> createForGuestAsync(DateTime now, CancellationToken cancelToken)
    {
        var (key, hash) = guestKey.Create();
        var basket = new Basket { GuestKeyHash = hash, LastUsedAt = now };
        db.Baskets.Add(basket);
        await db.SaveChangesAsync(cancelToken);
        return (basket.Id, key);
    }

    private Task mergeAsync(Guid? accountId, CancellationToken cancelToken) =>
        accountId is { } id ? merge.MergeAsync(id, cancelToken) : Task.CompletedTask;

    // Null for a visitor without a key. Never a comparison with null, which would find the baskets of the accounts.
    private IQueryable<Basket>? findOwn(Guid? accountId)
    {
        if (accountId is { } id)
            return db.Baskets.Where(b => b.AccountId == id);
        return guestKey.FindHash() is { } hash ? db.Baskets.Where(b => b.GuestKeyHash == hash) : null;
    }

    private async Task<BasketDTO> readAsync(Guid? basketId, CancellationToken cancelToken)
    {
        if (basketId == null)
            return new() { Items = [], Subtotal = 0 };
        var rows = await db.BasketItems.Where(i => i.BasketId == basketId).Select(i => new
        {
            i.Id,
            i.ProductId,
            i.Quantity,
            i.Product.Name,
            i.Product.Price,
            i.Product.Stock,
            i.Product.IsActive,
            PictureId = i.Product.Pictures.OrderBy(p => p.Position).ThenBy(p => p.Id).Select(p => (Guid?)p.Id).FirstOrDefault()
        }).ToArrayAsync(cancelToken);
        return new()
        {
            // As they were put in: the ids begin with the time. Here and not in the database, because SQL Server orders ids in its own way.
            Items =
            [
                .. rows.OrderBy(r => r.Id).Select(r => new BasketItemDTO
                {
                    ProductId = r.ProductId,
                    Name = r.Name,
                    UnitPrice = r.Price,
                    PictureId = r.PictureId,
                    Quantity = r.Quantity,
                    LineTotal = OrderMath.LineTotal(r.Price, r.Quantity),
                    Available = r.Stock,
                    Problem = !r.IsActive ? BasketProblem.Unavailable : r.Quantity > r.Stock ? BasketProblem.LessInStock : null
                })
            ],
            Subtotal = OrderMath.Subtotal(rows.Select(r => (r.Price, r.Quantity)))
        };
    }
}
