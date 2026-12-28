using System.Diagnostics;
using CommonLibraries;
using LetsShop.Common.Authorization;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Orders.Services.States;
using LetsShop.Tests.Harness;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Tests.Orders;

/// <summary>
/// The lists of the administrators are fast enough with 100,000 orders. This takes minutes, so it only runs with
/// <c>LETSSHOP_SPEED_TESTS=1</c>, and on an engine other than SQLite also with <c>LETSSHOP_LIVE_TESTS=1</c>.
/// </summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
public sealed class AdminOrderSpeedTests(InternalDbType type)
{
    private const int OrderCount = 100_000;
    private static readonly TimeSpan limit = TimeSpan.FromMilliseconds(200);
    private OrderShop _shop = null!;

    [OneTimeSetUp]
    public async Task Fill()
    {
        if (Environment.GetEnvironmentVariable("LETSSHOP_SPEED_TESTS") != "1")
            Assert.Ignore("Set LETSSHOP_SPEED_TESTS=1 to run the tests that fill a database with 100,000 orders.");
        _shop = new(type);
        var product = await _shop.AddProductAsync(stock: 1_000_000);
        foreach (var numbers in Enumerable.Range(1, OrderCount).Chunk(2000))
        {
            await using var db = _shop.Open();
            db.ChangeTracker.AutoDetectChangesEnabled = false;
            db.Orders.AddRange(numbers.Select(number => createOrder(product, number)));
            await db.SaveChangesAsync();
        }
        await countRowsAsync();
    }

    [OneTimeTearDown]
    public ValueTask Stop() => _shop?.DisposeAsync() ?? default; // null when this engine is left out

    [Test]
    public async Task Every_list_of_the_administrators_is_fast()
    {
        var client = TestShop.SignIn(_shop.One, Guid.NewGuid(), Permission.OrderReader);
        var times = new List<(string Query, TimeSpan Fastest)>();
        foreach (var query in new[]
        {
            "", "count=100", "count=20&offset=99900", "status=Delivered", "status=Delivered&offset=50000", "status=PendingPayment", "status=Shipped",
            "attention=true", "attention=true&status=Paid", "search=100777", "search=example.com", "search=customer77@", "search=nobody",
            "search=example.com&status=Shipped", "search=example.com&attention=true", "search=nobody&attention=true",
            "search=example.com&status=Shipped&attention=true"
        })
            times.Add((query, await measureAsync(() => client.GetAsync<PaginationDTO<AdminOrderDTO>>($"/api/admin/orders?{query}"))));
        times.Add(("the end of the time to pay", await measureAsync(() => OrderShop.UseAsync<IExpiredOrderService>(_shop.One, s => s.CancelExpiredAsync(default)))));

        foreach (var (query, fastest) in times)
            TestContext.Out.WriteLine($"{type} {fastest.TotalMilliseconds,7:F1} ms  {query}");
        Assert.That(times.Where(t => t.Fastest >= limit).Select(t => $"{t.Query}: {t.Fastest.TotalMilliseconds:F0} ms"), Is.Empty);
    }

    // The fastest run counts: whatever else this computer does can only make a request slower.
    private static async Task<TimeSpan> measureAsync(Func<Task> run)
    {
        await run(); // the first one also reads from the disk and makes the plan
        var fastest = TimeSpan.MaxValue;
        for (var i = 0; i < 10; i++)
        {
            var start = Stopwatch.GetTimestamp();
            await run();
            var time = Stopwatch.GetElapsedTime(start);
            fastest = time < fastest ? time : fastest;
        }
        return fastest;
    }

    private static Order createOrder(Product product, int number)
    {
        var order = TestRows.Order(product, Guid.NewGuid(), number: 100_000 + number, email: $"Customer{number % 30_000}@example.com");
        order.Status = (number % 100) switch
        {
            < 85 => OrderStatus.Delivered,
            < 90 => OrderStatus.Shipped,
            < 95 => OrderStatus.Paid,
            99 when number % 1000 == 99 => OrderStatus.PendingPayment,
            _ => OrderStatus.Canceled
        };
        order.ReservedUntil = order.Status == OrderStatus.PendingPayment ? order.ReservedUntil : null;
        order.Attention = number % 200 == 1 ? "A refund failed." : null;
        foreach (var kind in new[] { OrderEventType.Created, OrderEventType.Paid, OrderEventType.Shipped })
            order.History.Add(new() { OrderId = order.Id, Type = kind, Actor = OrderActor.Shop, CreatedAt = TestRows.Now });
        return order;
    }

    // An engine does this by itself after some time.
    private async Task countRowsAsync()
    {
        await using var db = _shop.Open();
        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(5));
        await db.Database.ExecuteSqlRawAsync(type switch
        {
            InternalDbType.Postgres => "VACUUM ANALYZE",
            InternalDbType.MsSql => "EXEC sp_updatestats",
            InternalDbType.MySql => "ANALYZE TABLE Orders, OrderItems, OrderEvents, Refunds",
            _ => "ANALYZE"
        });
    }
}
