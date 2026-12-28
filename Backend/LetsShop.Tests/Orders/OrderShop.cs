using LetsShop.Common.Services.Accounts;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Database;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Harness.StandIns;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Orders;

/// <summary>
/// Two servers of a shop with stand-ins for what orders need from others. Products and baskets are put into the database, so that a test
/// says exactly what is there.
/// </summary>
internal sealed class OrderShop : IAsyncDisposable
{
    public OrderShop(InternalDbType type)
    {
        Shop = new(type)
        {
            AddServices = services => services.AddSingleton<IOrderPaymentService>(Payments).AddSingleton<IPaymentModeService>(Mode)
                .AddSingleton<IAccountNameService>(Names).AddSingleton<IShopAuditService>(Audit).AddSingleton<TimeProvider>(Clock)
        };
        Payments.WhenClosed = cancelAsync;
        (One, Two) = (Shop.StartServer(), Shop.StartServer());
    }

    public TestShop Shop { get; }

    public TestApp One { get; }

    public TestApp Two { get; }

    public TestOrderPaymentService Payments { get; } = new();

    public TestPaymentModeService Mode { get; } = new();

    public TestAccountNameService Names { get; } = new();

    public TestAuditService Audit { get; } = new();

    public TestClock Clock { get; } = new(TestRows.Now);

    public AppDb Open() => Shop.Database.Open();

    public async Task<Product> AddProductAsync(int stock = 10, long price = 1099)
    {
        var product = TestRows.Product(stock);
        product.Price = price;
        await saveAsync(product);
        return product;
    }

    public async Task<DeliveryMethod> AddDeliveryMethodAsync(long price = 500)
    {
        var method = TestRows.DeliveryMethod();
        method.Price = price;
        await saveAsync(method);
        return method;
    }

    /// <summary>A customer with these products in the basket, in this order.</summary>
    public async Task<TestBuyer> AddBuyerAsync(params (Product Product, int Quantity)[] items)
    {
        var buyer = new TestBuyer(this, Guid.NewGuid());
        await buyer.FillBasketAsync(items);
        return buyer;
    }

    public async Task<Order> OrderAsync(Guid id)
    {
        await using var db = Open();
        return await db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.History).SingleAsync(o => o.Id == id);
    }

    public async Task<int> StockOfAsync(Product product)
    {
        await using var db = Open();
        return await db.Products.Where(p => p.Id == product.Id).Select(p => p.Stock).SingleAsync();
    }

    /// <summary>Lets requests run into a change that somebody has made and not committed yet, and commits it when they wait.</summary>
    public async Task<T[]> WhileAsync<T>(Func<AppDb, Task> change, params Func<Task<T>>[] requests)
    {
        await using var db = Open();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        await change(db);
        var running = requests.Select(request => request()).ToArray();
        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.That(running.Any(r => r.IsCompleted), Is.False, "nobody waited for the change");
        await transaction.CommitAsync();
        return await Task.WhenAll(running);
    }

    public ValueTask DisposeAsync() => Shop.DisposeAsync();

    // What the payments do: the order is canceled, and its goods are in stock again.
    private async Task cancelAsync(Guid orderId)
    {
        await using var db = Open();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        if (await db.Orders.Where(o => o.Id == orderId && o.Status == OrderStatus.PendingPayment)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Canceled).SetProperty(o => o.Version, o => o.Version + 1)) == 0)
            return;
        foreach (var item in await db.OrderItems.AsNoTracking().Where(i => i.OrderId == orderId).ToArrayAsync())
            await db.Products.Where(p => p.Id == item.ProductId).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + item.Quantity));
        await transaction.CommitAsync();
    }

    private async Task saveAsync(object row)
    {
        await using var db = Open();
        db.Add(row);
        await db.SaveChangesAsync();
    }
}
