using System.Collections.Concurrent;
using LetsShop.Common.Settings;
using LetsShop.Database;
using LetsShop.Services.Orders.Models.Counters;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsShop.Tests.Orders;

[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class OrderPreparationTests(InternalDbType type)
{
    [Test]
    public async Task Servers_that_start_together_make_the_counters_once()
    {
        await using var shop = new TestShop(type);
        await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(shop.StartServer)));
        await using var db = shop.Database.Open();
        var counters = await db.Counters.ToDictionaryAsync(c => c.Name, c => c.Value);
        Assert.That(counters.Keys, Is.EquivalentTo(new[] { CounterNames.OrderNumber, CounterNames.StripeListLive, CounterNames.StripeListTest }));
        Assert.That(counters[CounterNames.OrderNumber], Is.EqualTo(100_000), "the first order is 100001");
        Assert.That(DateTimeOffset.FromUnixTimeSeconds(counters[CounterNames.StripeListLive]), Is.EqualTo(DateTimeOffset.UtcNow).Within(TimeSpan.FromMinutes(5)));
    }

    [Test]
    public async Task A_counter_that_is_there_stays_and_a_lost_one_goes_on_after_the_newest_order()
    {
        await using var shop = new TestShop(type);
        shop.StartServer();
        await using var db = shop.Database.Open();
        await db.Counters.Where(c => c.Name == CounterNames.OrderNumber).ExecuteDeleteAsync();
        await db.Counters.Where(c => c.Name == CounterNames.StripeListTest).ExecuteUpdateAsync(s => s.SetProperty(c => c.Value, 5));
        db.Orders.Add(TestRows.Order(await productIn(db), number: 100_042));
        await db.SaveChangesAsync();

        shop.StartServer();
        Assert.That(await valueOf(CounterNames.OrderNumber), Is.EqualTo(100_042));
        Assert.That(await valueOf(CounterNames.StripeListTest), Is.EqualTo(5));

        Task<long> valueOf(string name) => db.Counters.Where(c => c.Name == name).Select(c => c.Value).SingleAsync();
    }

    [Test]
    public async Task Orders_in_another_currency_refuse_the_start()
    {
        var log = new ConcurrentQueue<string>();
        await using var database = new TestEngineDatabase(type);
        await database.MigrateAsync();
        await using (var db = database.Open())
        {
            db.Orders.Add(TestRows.Order(await productIn(db), currency: "usd"));
            await db.SaveChangesAsync();
        }
        Assert.That(() => startAsync("eur"), Throws.Exception);
        Assert.That(log, Has.One.EqualTo("The application cannot start: ShopSettings:Currency is \"eur\", but the shop has orders in \"usd\", "
            + "and its prices are numbers without a currency. Set it back to \"usd\"."));
        Assert.That(() => startAsync("usd"), Throws.Nothing);

        async Task startAsync(string currency)
        {
            await using var app = new TestApp([.. database.Settings, ("ShopSettings:Currency", currency)])
            {
                AddServices = services => services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(log))
            };
            app.CreateClient();
        }
    }

    private static async Task<Services.Catalog.Models.Products.Product> productIn(AppDb db)
    {
        var product = TestRows.Product();
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }
}
