using System.Data;
using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Amounts;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Services.Baskets;
using LetsShop.Services.Baskets.Services;
using LetsShop.Services.Catalog;
using LetsShop.Services.Catalog.Services.Products;
using LetsShop.Services.Orders.Models.Addresses;
using LetsShop.Services.Orders.Models.Counters;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Services.Addresses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Orders.Services.Checkout;

/// <summary>The transaction that turns a basket into an order and takes the goods from the stock.</summary>
internal sealed class OrderPlacementService(IOrdersDbContext db, IBasketDbContext baskets, ICatalogDbContext catalog, IPaymentModeService mode,
    ICrashPointService crashPoints, IOptionsMonitor<ShopSettings> settings, TimeProvider time)
{
    /// <summary>The goods are taken, and the order is not saved yet.</summary>
    public const string StockTaken = "order: stock taken";

    private DateTime now => time.GetUtcNow().UtcDateTime;

    /// <summary>Places the order, all of it or nothing.</summary>
    /// <param name="order">The order.</param>
    /// <param name="staying">Unpaid orders of the account that nobody can cancel now, so this one is placed next to them.</param>
    /// <param name="cancelToken">Stops it.</param>
    /// <returns>The id of the order. Null when other unpaid orders of the account have to be canceled first.</returns>
    public async Task<(Guid? OrderId, Guid[] Unpaid)> TryPlaceAsync(NewOrder order, IReadOnlySet<Guid> staying, CancellationToken cancelToken)
    {
        var (accountId, input) = (order.AccountId, order.Input);
        var ownOrders = db.Orders.Where(o => o.AccountId == accountId);
        var basketId = await baskets.Baskets.Where(b => b.AccountId == accountId).Select(b => b.Id).SingleOrDefaultAsync(cancelToken);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
        // First: another checkout of this account, in a second tab or on another server, waits here until this one is over.
        if (!await baskets.UseAsync(basketId, now, cancelToken))
            throw Errors.BasketEmpty();
        if (await ownOrders.AnyAsync(o => o.CheckoutId == input.CheckoutId, cancelToken))
            throw Errors.CheckoutUsed(); // by a request that was faster; the caller looks at its order
        var lines = await readLinesAsync(basketId, cancelToken);
        if (lines.Length == 0)
            throw Errors.BasketEmpty();
        var delivery = await db.DeliveryMethods.AsNoTracking().SingleOrDefaultAsync(m => m.Id == input.DeliveryMethodId && m.IsActive, cancelToken)
            ?? throw Errors.DeliveryMethodNotFound();
        checkLines(lines, delivery, input.ExpectedTotal);
        // After the checks above, so that nobody loses an unpaid order for one that is refused. Before the stock, because it holds goods.
        var unpaid = await ownOrders.Where(o => o.Status == OrderStatus.PendingPayment && !o.IsPaymentProcessing).Select(o => o.Id)
            .ToArrayAsync(cancelToken);
        if (unpaid.Except(staying).ToArray() is { Length: > 0 } inTheWay)
            return (null, inTheWay);

        if (await catalog.TakeStockAsync(lines.Select(l => (l.ProductId, l.Quantity, l.Price)), now, cancelToken) is { } missing)
            throw await refusalAsync(lines, missing, delivery, cancelToken);
        await crashPoints.ReachedAsync(StockTaken);

        var row = create(order, lines, delivery, await nextNumberAsync(cancelToken));
        db.Orders.Add(row);
        if (input is { SaveAddress: true, Address: not null }
            && await db.Addresses.CountAsync(a => a.AccountId == accountId, cancelToken) < Address.MaxPerAccount)
            db.Addresses.Add(order.Address.ToAddress(accountId, isDefault: false));
        await db.SaveChangesAsync(cancelToken);
        // That is what was ordered. Another tab that puts something in waits for the row of the basket, and its item is for the next order.
        await baskets.BasketItems.Where(i => i.BasketId == basketId).ExecuteDeleteAsync(cancelToken);
        await transaction.CommitAsync(cancelToken);
        return (row.Id, []);
    }

    private async Task<CheckoutLine[]> readLinesAsync(Guid basketId, CancellationToken cancelToken)
    {
        var lines = await baskets.BasketItems.Where(i => i.BasketId == basketId).Select(i => new CheckoutLine(i.Id, i.ProductId, i.Quantity,
            i.Product.Name, i.Product.Brand.Name, i.Product.ProductType.Name, i.Product.Price, i.Product.IsActive)).ToArrayAsync(cancelToken);
        return [.. lines.OrderBy(l => l.BasketItemId)]; // as the basket shows them
    }

    private static void checkLines(CheckoutLine[] lines, DeliveryMethod delivery, long expectedTotal)
    {
        var gone = lines.Where(l => !l.IsActive).Select(l => l.ProductId).ToArray();
        if (gone.Length > 0)
            throw Errors.ProductUnavailable(gone);
        var total = totalOf(lines, delivery);
        if (total != expectedTotal)
            throw Errors.TotalChanged(total);
    }

    private static long totalOf(CheckoutLine[] lines, DeliveryMethod delivery)
    {
        try
        {
            return OrderMath.Total(subtotalOf(lines), delivery.Price);
        }
        catch (OverflowException)
        {
            throw Errors.InvalidInput("The total is more than an order can have.");
        }
    }

    private static long subtotalOf(CheckoutLine[] lines) => OrderMath.Subtotal(lines.Select(l => (l.Price, l.Quantity)));

    /// <summary>Why a product could not be taken: somebody bought or changed it after the basket was read, or there were too few all along.</summary>
    private async Task<AppException> refusalAsync(CheckoutLine[] lines, Guid productId, DeliveryMethod delivery, CancellationToken cancelToken)
    {
        var product = await catalog.Products.Where(p => p.Id == productId).Select(p => new { p.IsActive, p.Price, p.Stock }).SingleAsync(cancelToken);
        if (!product.IsActive)
            return Errors.ProductUnavailable([productId]);
        var line = lines.Single(l => l.ProductId == productId);
        if (product.Price != line.Price)
            return Errors.TotalChanged(totalOf([.. lines.Select(l => l == line ? l with { Price = product.Price } : l)], delivery));
        // Between the two looks somebody may have put enough back. Then the next try works.
        return product.Stock < line.Quantity ? Errors.NotEnoughStock(productId, product.Stock) : Errors.CheckoutBusy();
    }

    private async Task<long> nextNumberAsync(CancellationToken cancelToken)
    {
        var counter = db.Counters.Where(c => c.Name == CounterNames.OrderNumber);
        // From here until the commit, all other checkouts of the shop wait for their number. So everything slow comes before it.
        if (await counter.ExecuteUpdateAsync(s => s.SetProperty(c => c.Value, c => c.Value + 1), cancelToken) == 0)
            throw new InvalidOperationException("The counter of the order numbers is missing. Restart the shop, which makes it again.");
        return await counter.Select(c => c.Value).SingleAsync(cancelToken);
    }

    private Order create(NewOrder order, CheckoutLine[] lines, DeliveryMethod delivery, long number)
    {
        var (createdAt, shop, address) = (now, settings.CurrentValue, order.Address);
        var row = new Order
        {
            Number = number,
            AccountId = order.AccountId,
            BuyerName = order.BuyerName,
            BuyerEmail = order.Input.Email.Trim(),
            SearchEmail = order.Input.Email.Trim().ToLowerInvariant(),
            CheckoutId = order.Input.CheckoutId,
            Status = OrderStatus.PendingPayment,
            Currency = shop.Currency,
            Subtotal = subtotalOf(lines),
            DeliveryPrice = delivery.Price,
            Total = totalOf(lines, delivery),
            DeliveryMethodName = delivery.Name,
            DeliveryTime = delivery.DeliveryTime,
            ShipFirstName = address.FirstName,
            ShipLastName = address.LastName,
            ShipLine1 = address.Line1,
            ShipLine2 = address.Line2,
            ShipCity = address.City,
            ShipState = address.State,
            ShipPostalCode = address.PostalCode,
            ShipCountry = address.Country,
            ReservedUntil = createdAt.AddMinutes(shop.ReservationMinutes),
            PaymentKind = mode.Mode == PaymentMode.Demo ? PaymentKind.Demo : PaymentKind.Stripe,
            CreatedAt = createdAt
        };
        row.Items.AddRange(lines.Select((line, index) => new OrderItem
        {
            OrderId = row.Id,
            ProductId = line.ProductId,
            ProductName = line.ProductName,
            BrandName = line.BrandName,
            TypeName = line.TypeName,
            UnitPrice = line.Price,
            Quantity = line.Quantity,
            Position = index + 1
        }));
        row.History.Add(new() { OrderId = row.Id, Type = OrderEventType.Created, Actor = OrderActor.Customer, CreatedAt = createdAt });
        return row;
    }
}
