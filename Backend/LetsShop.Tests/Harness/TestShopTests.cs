using System.Net;
using LetsShop.Common.Authorization;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Common.Settings;
using LetsShop.Database;
using LetsShop.Services.Orders.Models.Counters;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Harness;

/// <summary>The harness itself: a test on it is worth nothing if a dead server is not dead.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class TestShopTests(InternalDbType type)
{
    [Test]
    public async Task Two_servers_are_one_shop()
    {
        await using var shop = new TestShop(type);
        var (one, two) = (shop.StartServer(), shop.StartServer());
        Assert.That(one.CreateClient().BaseAddress, Is.Not.EqualTo(two.CreateClient().BaseAddress));
        await using (var scope = one.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            db.Products.Add(TestRows.Product());
            await db.SaveChangesAsync();
        }
        await using (var scope = two.Services.CreateAsyncScope())
            Assert.That(await scope.ServiceProvider.GetRequiredService<AppDb>().Products.CountAsync(), Is.EqualTo(1));
        foreach (var server in new[] { one, two })
        {
            Assert.That((await server.CreateClient().GetAsync("/api/admin/overview")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await TestShop.SignIn(server, Guid.NewGuid()).GetAsync("/api/admin/overview")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That((await TestShop.SignIn(server, Guid.NewGuid(), Permission.OrderReader).GetAsync("/api/admin/overview")).StatusCode,
                Is.Not.EqualTo(HttpStatusCode.Unauthorized).And.Not.EqualTo(HttpStatusCode.Forbidden));
        }
    }

    [Test]
    public async Task A_dead_server_leaves_nothing_and_blocks_nobody()
    {
        await using var shop = new TestShop(type);
        var (dying, other) = (shop.StartServer(), shop.StartServer());
        await shop.CrashPoints.DieAtAsync("test: before the commit", () => changeAsync(dying));

        await changeAsync(other).WaitAsync(TimeSpan.FromSeconds(30)); // the same rows, so it would wait for a lock
        await using (var db = shop.Database.Open())
            Assert.That(await db.Counters.Where(c => c.Name == CounterNames.OrderNumber).Select(c => c.Value).SingleAsync(), Is.EqualTo(7));
        Assert.That(shop.CrashPoints.Dead.IsCompleted, Is.False, "a dead server does not go on");
        shop.CrashPoints.Dispose();
        Assert.That(() => shop.CrashPoints.Dead, Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task What_a_dead_request_asserts_does_not_fail_the_test()
    {
        await using var shop = new TestShop(type);
        var server = shop.StartServer();
        await shop.CrashPoints.DieAtAsync("test: before the commit", async () =>
        {
            try
            {
                await changeAsync(server);
            }
            catch (OperationCanceledException)
            {
                Assert.Fail("The request had to succeed.");
            }
        });
        shop.CrashPoints.Dispose();
        Assert.That(() => shop.CrashPoints.Dead, Throws.InstanceOf<AssertionException>());
    }

    private static async Task changeAsync(TestApp server)
    {
        await using var scope = server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Counters.Where(c => c.Name == CounterNames.OrderNumber).ExecuteUpdateAsync(s => s.SetProperty(c => c.Value, 7));
        db.Counters.Add(new() { Name = "test", Value = 1 });
        await db.SaveChangesAsync();
        await scope.ServiceProvider.GetRequiredService<ICrashPointService>().ReachedAsync("test: before the commit");
        await transaction.CommitAsync();
    }
}
