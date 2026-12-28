using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Refunds;
using LetsShop.Services.Orders.Services.States;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace LetsShop.Tests.Orders;

/// <summary>The states of an order, and which change leads from one to another.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class OrderStateTests(InternalDbType type)
{
    private static readonly Guid admin = Guid.NewGuid();
    private OrderShop _shop = null!;

    public enum Change
    {
        Pay,
        Cancel,
        Ship,
        Deliver,
        AllMoneyIsBack,
        MoneyIsThereAgain
    }

    [OneTimeSetUp]
    public void Start() => _shop = new(type);

    [OneTimeTearDown]
    public ValueTask Stop() => _shop?.DisposeAsync() ?? default; // null when this engine is left out

    [Test]
    public async Task Nothing_but_the_table_of_the_states_is_possible()
    {
        var table = new Dictionary<(OrderStatus, Change), OrderStatus>
        {
            [(OrderStatus.PendingPayment, Change.Pay)] = OrderStatus.Paid,
            [(OrderStatus.PendingPayment, Change.Cancel)] = OrderStatus.Canceled,
            [(OrderStatus.Paid, Change.Ship)] = OrderStatus.Shipped,
            [(OrderStatus.Shipped, Change.Deliver)] = OrderStatus.Delivered,
            [(OrderStatus.Paid, Change.AllMoneyIsBack)] = OrderStatus.Refunded,
            [(OrderStatus.Shipped, Change.AllMoneyIsBack)] = OrderStatus.Refunded,
            [(OrderStatus.Delivered, Change.AllMoneyIsBack)] = OrderStatus.Refunded,
            [(OrderStatus.Refunded, Change.MoneyIsThereAgain)] = OrderStatus.Paid
        };
        var product = await _shop.AddProductAsync();
        foreach (var status in Enum.GetValues<OrderStatus>())
            foreach (var change in Enum.GetValues<Change>())
            {
                var order = await addAsync(status, product);
                if (change == Change.AllMoneyIsBack)
                    await addRefundAsync(order, order.Total, RefundStatus.Succeeded);
                var stock = await _shop.StockOfAsync(product);

                var isDone = await tryAsync(order, change);

                var isPossible = table.TryGetValue((status, change), out var next);
                var seen = await _shop.OrderAsync(order.Id);
                Assert.That((isDone, seen.Status), Is.EqualTo((isPossible, isPossible ? next : status)), $"{change} when it is {status}");
                Assert.That(seen.History, Has.Count.EqualTo(isPossible ? 1 : 0), $"{change} when it is {status}");
                var back = isPossible && change == Change.Cancel ? 1 : 0;
                Assert.That(await _shop.StockOfAsync(product), Is.EqualTo(stock + back), $"{change} when it is {status}");
            }
    }

    [Test]
    public async Task A_payment_makes_an_order_paid_and_tells_both_sides()
    {
        var order = await addAsync(OrderStatus.PendingPayment);
        await using (var db = _shop.Open())
            await db.Orders.Where(o => o.Id == order.Id).ExecuteUpdateAsync(s => s.SetProperty(o => o.PaymentKind, PaymentKind.Stripe)
                .SetProperty(o => o.PaymentIntentId, $"pi_{order.Number}").SetProperty(o => o.PaymentError, "Your card was declined.")
                .SetProperty(o => o.IsPaymentProcessing, true));

        foreach (var wrong in new ConfirmedPayment[]
        {
            new($"pi_{order.Number}", 1598, "usd"), new($"pi_{order.Number}", 1599, "eur"), new("pi_other", 1599, "usd"), new(null, 1599, "usd")
        })
            Assert.That(await payAsync(wrong), Is.False, $"{wrong}");
        Assert.That(mailsOf(order), Is.Empty);

        Assert.That(await payAsync(new($"pi_{order.Number}", 1599, "usd")), Is.True);
        Assert.That(await payAsync(new($"pi_{order.Number}", 1599, "usd")), Is.False, "the event comes twice");
        var paid = await _shop.OrderAsync(order.Id);
        Assert.That((paid.Status, paid.PaidAt, paid.ReservedUntil, paid.IsPaymentProcessing, paid.PaymentError),
            Is.EqualTo((OrderStatus.Paid, (DateTime?)TestRows.Now, (DateTime?)null, false, (string?)null)));
        Assert.That(paid.History.Select(e => (e.Type, e.Actor)), Is.EqualTo(new[] { (OrderEventType.Paid, OrderActor.Stripe) }));
        Assert.That(mailsOf(order), Is.EqualTo(new[] { $"paid {order.Number}", $"seller: new order {order.Number}" }));

        Task<bool> payAsync(ConfirmedPayment payment) =>
            OrderShop.UseAsync<IOrderStateService, bool>(_shop.One, states => states.PayAsync(order.Id, payment, default));
    }

    [Test]
    public async Task Only_an_order_of_the_simulation_is_paid_by_simulation()
    {
        var order = await addAsync(OrderStatus.PendingPayment);
        await setAsync(order, s => s.SetProperty(o => o.PaymentKind, PaymentKind.Stripe));
        Assert.That(await tryAsync(order, Change.Pay), Is.False);
        await setAsync(order, s => s.SetProperty(o => o.PaymentKind, PaymentKind.Demo));
        Assert.That(await tryAsync(order, Change.Pay), Is.True);
        Assert.That((await _shop.OrderAsync(order.Id)).History.Single().Actor, Is.EqualTo(OrderActor.Customer));
    }

    [Test]
    public async Task An_order_is_shipped_corrected_and_delivered_by_administrators()
    {
        var order = await addAsync(OrderStatus.Paid);
        _shop.Names.Names[admin] = "Grace Example";
        var client = OrderShop.AdministratorOn(_shop.One, admin);

        await client.CallAsync<object>(HttpMethod.Post, $"/api/admin/orders/{order.Id}/ship", new { trackingNumber = " T1 " });
        await client.CallAsync<object>(HttpMethod.Put, $"/api/admin/orders/{order.Id}/tracking", new { trackingNumber = "T1" }); // the same one
        await client.CallAsync<object>(HttpMethod.Put, $"/api/admin/orders/{order.Id}/tracking", new { trackingNumber = "T2" });
        await client.CallAsync<object>(HttpMethod.Put, $"/api/admin/orders/{order.Id}/tracking", new { trackingNumber = " " });
        await client.CallAsync<object>(HttpMethod.Post, $"/api/admin/orders/{order.Id}/deliver");
        Assert.That(await client.TryAsync(HttpMethod.Put, $"/api/admin/orders/{order.Id}/tracking", new { trackingNumber = "T3" }),
            Is.EqualTo("409 OrderWrongStatus"));

        var seen = await _shop.OrderAsync(order.Id);
        Assert.That((seen.ShippedAt, seen.DeliveredAt, seen.TrackingNumber), Is.EqualTo(((DateTime?)TestRows.Now, (DateTime?)TestRows.Now, (string?)null)));
        Assert.That(seen.History.OrderBy(e => e.Id).Select(e => (e.Type, e.Note, e.Actor, e.ActorAccountId)), Is.EqualTo(new[]
        {
            (OrderEventType.Shipped, "T1", OrderActor.Administrator, (Guid?)admin), (OrderEventType.TrackingCorrected, "T2", OrderActor.Administrator, admin),
            (OrderEventType.TrackingCorrected, null, OrderActor.Administrator, admin), (OrderEventType.Delivered, null, OrderActor.Administrator, admin)
        }));
        Assert.That(mailsOf(order), Is.EqualTo(new[] { $"shipped {order.Number} T1", $"shipped {order.Number} T2", $"shipped {order.Number}" }));
        Assert.That(_shop.AuditOf(order).Select(e => (e.Kind, e.Changes.SingleOrDefault()?.Old, e.Changes.SingleOrDefault()?.New)), Is.EqualTo(new[]
        {
            (AuditKind.OrderShipped, null, "T1"), (AuditKind.TrackingCorrected, "T1", "T2"), (AuditKind.TrackingCorrected, "T2", null),
            (AuditKind.OrderDelivered, (string?)null, (string?)null)
        }));
    }

    [Test]
    public async Task Two_administrators_ship_an_order_once()
    {
        var order = await addAsync(OrderStatus.Paid);
        var outcomes = await _shop.WhileAsync(db => OrderShop.TouchAsync(db, order.Id), ship(_shop.One, "T1"), ship(_shop.Two, "T2"));
        Assert.That(outcomes, Is.EquivalentTo(new[] { "200", "409 OrderWrongStatus" }));
        Assert.That(mailsOf(order), Has.Length.EqualTo(1));

        Func<Task<string>> ship(TestApp server, string number) =>
            () => OrderShop.AdministratorOn(server, admin).TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/ship", new { trackingNumber = number });
    }

    [TestCase(1599, 0, false)]
    [TestCase(1000, 599, false)]
    [TestCase(1000, 598, true)]
    public async Task An_order_is_not_shipped_when_all_of_its_money_is_back_or_on_its_way(long refunded, long lost, bool isPossible)
    {
        var order = await addAsync(OrderStatus.Paid);
        await setAsync(order, s => s.SetProperty(o => o.RefundedAmount, refunded).SetProperty(o => o.LostAmount, lost));
        Assert.That(await tryAsync(order, Change.Ship), Is.EqualTo(isPossible));
    }

    [TestCase(OrderStatus.Paid)]
    [TestCase(OrderStatus.Shipped)]
    [TestCase(OrderStatus.Delivered)]
    public async Task An_order_whose_refund_failed_is_what_it_was(OrderStatus before)
    {
        var order = await addAsync(before);
        await setAsync(order, s => s.SetProperty(o => o.LostAmount, 99));
        var refund = await addRefundAsync(order, 1500, RefundStatus.Pending);
        Assert.That(await tryAsync(order, Change.AllMoneyIsBack), Is.False, "it is only on its way");

        await using var db = _shop.Open();
        await db.Refunds.Where(r => r.Id == refund.Id).ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, RefundStatus.Succeeded));
        Assert.That(await tryAsync(order, Change.AllMoneyIsBack), Is.True);
        Assert.That((await _shop.OrderAsync(order.Id)).Status, Is.EqualTo(OrderStatus.Refunded));

        await db.Refunds.Where(r => r.Id == refund.Id).ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, RefundStatus.Failed));
        Assert.That(await tryAsync(order, Change.MoneyIsThereAgain), Is.True);
        var seen = await _shop.OrderAsync(order.Id);
        Assert.That(seen.Status, Is.EqualTo(before));
        Assert.That(seen.History.OrderBy(e => e.Id).Select(e => e.Type), Is.EqualTo(new[] { OrderEventType.Refunded, OrderEventType.RefundedUndone }));
    }

    [Test]
    public void The_state_follows_the_money_only_in_its_transaction() =>
        Assert.That(() => OrderShop.UseAsync<IOrderStateService, bool>(_shop.One, s => s.SettleAsync(Guid.NewGuid(), OrderActor.Stripe, null, default)),
            Throws.InvalidOperationException);

    [Test]
    public async Task An_order_that_is_not_there_is_not_found()
    {
        var client = OrderShop.AdministratorOn(_shop.One, admin);
        foreach (var (method, path) in new[] { ("POST", "ship"), ("PUT", "tracking"), ("POST", "deliver"), ("POST", "cancel"), ("POST", "notes") })
            Assert.That(await client.TryAsync(new(method), $"/api/admin/orders/{Guid.NewGuid()}/{path}", new { text = "Where is it?" }),
                Is.EqualTo("404 OrderNotFound"), path);
        Assert.That(await client.TryAsync(HttpMethod.Get, $"/api/admin/orders/{Guid.NewGuid()}"), Is.EqualTo("404 OrderNotFound"));
    }

    private async Task<bool> tryAsync(Order order, Change change)
    {
        var client = OrderShop.AdministratorOn(_shop.One, admin);
        switch (change)
        {
            case Change.Pay:
                return await OrderShop.UseAsync<IOrderStateService, bool>(_shop.One, s => s.PayAsync(order.Id, new(null, order.Total, "usd"), default));
            case Change.Cancel:
                return await OrderShop.UseAsync<IOrderStateService, bool>(_shop.One,
                    s => s.CancelAsync(order.Id, new(CancelReason.Administrator, PaymentIntentId: null, admin), default));
            case Change.Ship:
                return await client.TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/ship", new { }) == "200";
            case Change.Deliver:
                return await client.TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/deliver") == "200";
            default:
                return await OrderShop.InTransactionAsync<IOrderStateService, bool>(_shop.One, s => s.SettleAsync(order.Id, OrderActor.Stripe, null, default));
        }
    }

    private async Task<Order> addAsync(OrderStatus status, Product? product = null)
    {
        var order = TestRows.Order(product ?? await _shop.AddProductAsync(), Guid.NewGuid());
        order.Status = status;
        order.ReservedUntil = status == OrderStatus.PendingPayment ? order.ReservedUntil : null;
        order.ShippedAt = status is OrderStatus.Shipped or OrderStatus.Delivered ? TestRows.Now : null;
        order.DeliveredAt = status == OrderStatus.Delivered ? TestRows.Now : null;
        return await _shop.AddOrderAsync(order);
    }

    private async Task<Refund> addRefundAsync(Order order, long amount, RefundStatus status)
    {
        var refund = new Refund
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Amount = amount,
            Status = status,
            Source = RefundSource.Admin,
            Reason = "All was missing",
            CreatedAt = TestRows.Now,
            UpdatedAt = TestRows.Now
        };
        await using var db = _shop.Open();
        db.Refunds.Add(refund);
        await db.SaveChangesAsync();
        return refund;
    }

    private async Task setAsync(Order order, Action<UpdateSettersBuilder<Order>> change)
    {
        await using var db = _shop.Open();
        await db.Orders.Where(o => o.Id == order.Id).ExecuteUpdateAsync(change);
    }

    private string[] mailsOf(Order order) => _shop.MailsOf(order);
}
