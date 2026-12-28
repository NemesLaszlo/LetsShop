using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Payments.Settings;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Jobs;

[Parallelizable(ParallelScope.All)]
public sealed class PaymentUpkeepJobTests
{
    [Test]
    public void It_runs_every_minute_without_a_setting()
    {
        var settings = new PaymentUpkeepJobSettings();
        Assert.That((settings.Enabled, settings.IntervalSettings.Interval), Is.EqualTo((true, TimeSpan.FromMinutes(1))));
    }

    [Test]
    public async Task The_shop_cancels_an_order_that_nobody_has_paid_by_itself()
    {
        var clock = new TestClock(TestRows.Now);
        await using var shop = new TestShop(InternalDbType.Sqlite) { AddServices = services => services.AddSingleton<TimeProvider>(clock) };
        await shop.Database.MigrateAsync();
        var product = TestRows.Product(stock: 9);
        var order = TestRows.Order(product);
        await using var db = shop.Database.Open();
        db.AddRange(product, order);
        await db.SaveChangesAsync();
        clock.Now = TestRows.Now.AddMinutes(30);

        shop.StartServer(); // the first run is at the start
        Assert.That(() => db.Orders.AsNoTracking().Select(o => o.Status).SingleAsync(), Is.EqualTo(OrderStatus.Canceled).After(20_000, 100));
        Assert.That(await db.Products.AsNoTracking().Select(p => p.Stock).SingleAsync(), Is.EqualTo(10));
    }
}
