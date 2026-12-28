using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Services.States;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Tests.Orders;

/// <summary>The real mails wait in the database with the change that they tell about.</summary>
[Parallelizable(ParallelScope.Self)]
public sealed class OrderMailTests
{
    [Test]
    public async Task Each_change_leaves_its_mails_in_the_same_transaction()
    {
        using var smtp = new SmtpStandIn();
        await using var shop = new OrderShop(InternalDbType.Sqlite, hasRealMails: true, TestMails.SettingsFor(smtp));
        var order = TestRows.Order(await shop.AddProductAsync(), Guid.NewGuid());
        await shop.AddOrderAsync(order);

        await shop.Shop.CrashPoints.DieAtAsync(TestCrashPoints.BeforeCommit, () => payAsync(shop.One));
        await using var db = shop.Open();
        Assert.That(await db.OutboxEmails.CountAsync(), Is.Zero);

        var hasSecondTransaction = false;
        shop.Shop.CrashPoints.DoAt(TestCrashPoints.BeforeCommit, () =>
        {
            shop.Shop.CrashPoints.DoAt(TestCrashPoints.BeforeTransaction, () => Task.FromResult(hasSecondTransaction = true));
            return Task.CompletedTask;
        });
        await payAsync(shop.Two);
        Assert.That(hasSecondTransaction, Is.False, "a server that dies between the two would leave a paid order without its mails");
        await OrderShop.UseAsync<IOrderStateService>(shop.Two, s => s.ShipAsync(order.Id, "T1", Guid.NewGuid(), default));
        var mails = await db.OutboxEmails.OrderBy(m => m.Id).ToArrayAsync();
        Assert.That(mails.Select(m => m.ToAddress), Is.EqualTo(new[] { "ada@example.com", "orders@example.com", "ada@example.com" }));
        Assert.That(mails[0].Body!.Text, Does.Contain("Ada Example\n1 Main Street\nSpringfield, IL 62701\nUS").And.Contain("Warm Gloves"));
        Assert.That(mails[2].Body!.Text, Does.Contain("T1"));

        Task payAsync(TestApp server) =>
            OrderShop.UseAsync<IOrderStateService>(server, s => s.PayAsync(order.Id, new(null, 1599, "usd"), default));
    }
}
