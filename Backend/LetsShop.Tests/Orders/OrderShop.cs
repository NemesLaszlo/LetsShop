using LetsShop.Common.Authorization;
using LetsShop.Common.Services.Accounts;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Mail;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Services.Saving;
using LetsShop.Common.Settings;
using LetsShop.Database;
using LetsShop.Services.App.Settings;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Email.Settings;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Payments.Settings;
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
    public OrderShop(InternalDbType type, bool hasRealMails = false, params (string Name, string Value)[] settings)
    {
        Shop = new(type, settings)
        {
            AddServices = services =>
            {
                Payments.Add(services);
                services.AddSingleton<IPaymentModeService>(Mode).AddSingleton<IOrderDisputeService>(Disputes).AddSingleton<IAccountNameService>(Names)
                    .AddSingleton<IShopAuditService>(Audit).AddSingleton<TimeProvider>(Clock);
                if (!hasRealMails)
                    services.AddSingleton<IShopMailService>(Mails);
                // The tests move the clock, so a job would cancel orders in the middle of another test.
                services.Configure<PaymentUpkeepJobSettings>(job => job.Enabled = false).Configure<SendEmailsJobSettings>(job => job.Enabled = false)
                    .Configure<CleanUpJobSettings>(job => job.Enabled = false);
            }
        };
        (One, Two) = (Shop.StartServer(), Shop.StartServer());
    }

    public TestShop Shop { get; }

    public TestApp One { get; }

    public TestApp Two { get; }

    public TestOrderPayments Payments { get; } = new();

    public TestPaymentModeService Mode { get; } = new();

    public TestDisputeService Disputes { get; } = new();

    public TestMailService Mails { get; } = new();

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

    public async Task<Order> AddOrderAsync(Order order)
    {
        await saveAsync(order);
        return order;
    }

    /// <summary>A browser in which an administrator of the orders is signed in.</summary>
    public static HttpClient AdministratorOn(TestApp server, Guid accountId) => TestShop.SignIn(server, accountId, Permission.OrderAdmin);

    public string[] MailsOf(Order order) => [.. Mails.Mails.Where(m => m.Contains($"{order.Number}", StringComparison.Ordinal))];

    public TestAuditService.Entry[] AuditOf(Order order) => [.. Audit.Entries.Where(e => e.Target == $"{order.Number}")];

    /// <summary>Calls a service on a server, as a job or an event of Stripe does.</summary>
    public static async Task<T> UseAsync<TService, T>(TestApp server, Func<TService, Task<T>> use) where TService : notnull
    {
        await using var scope = server.Services.CreateAsyncScope();
        return await use(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <inheritdoc cref="UseAsync{TService, T}"/>
    public static async Task UseAsync<TService>(TestApp server, Func<TService, Task> use) where TService : notnull
    {
        await using var scope = server.Services.CreateAsyncScope();
        await use(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>Calls a service that has to be part of a transaction.</summary>
    public static async Task<T> InTransactionAsync<TService, T>(TestApp server, Func<TService, Task<T>> use) where TService : notnull
    {
        await using var scope = server.Services.CreateAsyncScope();
        await using var transaction = await scope.ServiceProvider.GetRequiredService<AppDb>().BeginAsync(default);
        var result = await use(scope.ServiceProvider.GetRequiredService<TService>());
        await transaction.CommitAsync();
        return result;
    }

    /// <summary>Holds the row of an order without changing the order. For <see cref="WhileAsync"/>.</summary>
    public static Task TouchAsync(AppDb db, Guid orderId) =>
        db.Orders.Where(o => o.Id == orderId).ExecuteUpdateAsync(s => s.SetProperty(o => o.Version, o => o.Version + 1));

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
        await using var transaction = await db.BeginAsync(default);
        await change(db);
        // Each on a thread of its own: SQLite waits for a lock without giving its thread back, also when it is called with "await".
        var running = requests.Select(Task.Run).ToArray();
        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.That(running.Any(r => r.IsCompleted), Is.False, "nobody waited for the change");
        await transaction.CommitAsync();
        return await Task.WhenAll(running);
    }

    public ValueTask DisposeAsync() => Shop.DisposeAsync();

    private async Task saveAsync(object row)
    {
        await using var db = Open();
        db.Add(row);
        await db.SaveChangesAsync();
    }
}
