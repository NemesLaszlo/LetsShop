using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Services.States;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Tests.Orders;

/// <summary>Unpaid orders are canceled by people and by the clock, and their goods come back once.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class OrderCancelTests(InternalDbType type)
{
    private static readonly Guid admin = Guid.NewGuid();
    private static readonly DateTime end = TestRows.Now.AddMinutes(30);
    private OrderShop _shop = null!;

    [OneTimeSetUp]
    public void Start() => _shop = new(type);

    [OneTimeTearDown]
    public ValueTask Stop() => _shop?.DisposeAsync() ?? default; // null when this engine is left out

    [SetUp]
    public async Task Reset()
    {
        _shop.Clock.Now = TestRows.Now;
        _shop.Payments.Answer = _ => null;
        _shop.Payments.Closed.Clear();
        // The end of the time to pay looks at all orders, also at those of the other tests.
        await using var db = _shop.Open();
        await db.Orders.ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Canceled).SetProperty(o => o.ReservedUntil, (DateTime?)null));
    }

    [Test]
    public async Task A_customer_cancels_an_own_order()
    {
        var (order, product) = await addAsync(quantity: 3);
        var buyer = new TestBuyer(_shop, order.AccountId!.Value);
        Assert.That(await cancelAsync(new TestBuyer(_shop, Guid.NewGuid())), Is.EqualTo("404 OrderNotFound"));
        Assert.That(await cancelAsync(buyer), Is.EqualTo("200"));
        Assert.That(await cancelAsync(buyer), Is.EqualTo("409 OrderWrongStatus"));

        var seen = await _shop.OrderAsync(order.Id);
        Assert.That((seen.Status, seen.CancelReason, seen.CanceledAt, seen.ReservedUntil),
            Is.EqualTo((OrderStatus.Canceled, (CancelReason?)CancelReason.Customer, (DateTime?)TestRows.Now, (DateTime?)null)));
        Assert.That(seen.History.Select(e => (e.Type, e.Actor, e.Note, e.ActorAccountId)),
            Is.EqualTo(new[] { (OrderEventType.Canceled, OrderActor.Customer, (string?)null, (Guid?)null) }));
        Assert.That(await _shop.StockOfAsync(product), Is.EqualTo(10));
        Assert.That((_shop.MailsOf(order), _shop.AuditOf(order)), Is.EqualTo((Array.Empty<string>(), Array.Empty<object>())), "the customer knows it");

        Task<string> cancelAsync(TestBuyer customer) => customer.Client.TryAsync(HttpMethod.Post, $"/api/orders/{order.Id}/cancel");
    }

    [Test]
    public async Task An_administrator_cancels_and_the_audit_says_who()
    {
        var (order, product) = await addAsync();
        var path = $"/api/admin/orders/{order.Id}/cancel";
        Assert.That(await OrderShop.AdministratorOn(_shop.One, admin).TryAsync(HttpMethod.Post, path), Is.EqualTo("200"));
        Assert.That(await OrderShop.AdministratorOn(_shop.Two, admin).TryAsync(HttpMethod.Post, path), Is.EqualTo("409 OrderWrongStatus"));

        Assert.That((await _shop.OrderAsync(order.Id)).History.Select(e => (e.Actor, e.ActorAccountId)),
            Is.EqualTo(new[] { (OrderActor.Administrator, (Guid?)admin) }));
        Assert.That(_shop.AuditOf(order).Select(e => e.Kind), Is.EqualTo(new[] { AuditKind.OrderCanceled }));
        Assert.That(await _shop.StockOfAsync(product), Is.EqualTo(10));
    }

    [TestCase(CloseResult.PaymentInProgress, "409 PaymentInProgress")]
    [TestCase(CloseResult.OtherMode, "409 OrderOfOtherMode")]
    [TestCase(null, "503 PaymentUnavailable")]
    public async Task An_order_stays_when_its_payment_says_so(CloseResult? answer, string expected)
    {
        var (order, product) = await addAsync();
        _shop.Payments.Answer = _ => answer ?? throw Errors.PaymentUnavailable();
        Assert.That(await OrderShop.AdministratorOn(_shop.One, admin).TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/cancel"), Is.EqualTo(expected));
        Assert.That(((await _shop.OrderAsync(order.Id)).Status, await _shop.StockOfAsync(product)), Is.EqualTo((OrderStatus.PendingPayment, 9)));
    }

    [Test]
    public async Task Everybody_who_cancels_at_the_same_moment_gives_the_goods_back_once()
    {
        for (var round = 0; round < 5; round++)
        {
            var (order, product) = await addAsync(quantity: 2);
            _shop.Clock.Now = end;
            var buyer = new TestBuyer(_shop, order.AccountId!.Value);
            var outcomes = await _shop.WhileAsync(db => OrderShop.TouchAsync(db, order.Id),
                () => buyer.Client.TryAsync(HttpMethod.Post, $"/api/orders/{order.Id}/cancel"),
                () => OrderShop.AdministratorOn(_shop.Two, admin).TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/cancel"),
                () => expireAsync(_shop.One), () => expireAsync(_shop.Two),
                () => OrderShop.UseAsync<IOrderPaymentService, string>(_shop.Two,
                    async payments => $"{await payments.CloseUnpaidAsync(order.Id, CancelReason.TooManyTries, null, default)}"));

            Assert.That(await _shop.StockOfAsync(product), Is.EqualTo(10), string.Join(", ", outcomes));
            var seen = await _shop.OrderAsync(order.Id);
            Assert.That(seen.History.Select(e => e.Type), Is.EqualTo(new[] { OrderEventType.Canceled }));
            Assert.That(outcomes.Count(o => o is "200" or "Closed"), Is.EqualTo(seen.CancelReason == CancelReason.Expired ? 0 : 1));
        }
    }

    [Test]
    public async Task Orders_with_the_same_products_are_canceled_at_the_same_moment()
    {
        for (var round = 0; round < 5; round++)
        {
            var (gloves, hat) = (await _shop.AddProductAsync(), await _shop.AddProductAsync());
            var orders = new[] { await addOrderAsync(gloves, hat), await addOrderAsync(hat, gloves) };
            var outcomes = await _shop.WhileAsync(
                db => db.Products.Where(p => p.Id == gloves.Id || p.Id == hat.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.UpdatedAt, TestRows.Now)),
                [.. orders.Select(order => (Func<Task<string>>)(() =>
                    OrderShop.AdministratorOn(_shop.One, admin).TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/cancel")))]);
            Assert.That(outcomes, Is.All.EqualTo("200"));
            Assert.That((await _shop.StockOfAsync(gloves), await _shop.StockOfAsync(hat)), Is.EqualTo((12, 12)));
        }

        Task<Order> addOrderAsync(Product first, Product second)
        {
            var order = TestRows.Order(first, Guid.NewGuid());
            order.Items.Add(new()
            {
                OrderId = order.Id,
                ProductId = second.Id,
                ProductName = second.Name,
                BrandName = "Peak",
                TypeName = "Hats",
                UnitPrice = second.Price,
                Quantity = 1,
                Position = 2
            });
            return _shop.AddOrderAsync(order);
        }
    }

    [Test]
    public async Task An_order_that_is_paid_and_canceled_at_the_same_moment_is_only_one_of_them()
    {
        for (var round = 0; round < 5; round++)
        {
            var (order, product) = await addAsync();
            var outcomes = await _shop.WhileAsync(db => OrderShop.TouchAsync(db, order.Id),
                async () => await payAsync(_shop.One, order) ? "200" : "not paid",
                () => OrderShop.AdministratorOn(_shop.Two, admin).TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/cancel"));

            Assert.That(outcomes.Count(o => o == "200"), Is.EqualTo(1));
            var isPaid = outcomes[0] == "200";
            Assert.That(((await _shop.OrderAsync(order.Id)).Status, await _shop.StockOfAsync(product)),
                Is.EqualTo(isPaid ? (OrderStatus.Paid, 9) : (OrderStatus.Canceled, 10)));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task A_payment_that_arrives_after_the_look_wins(bool isExpired)
    {
        var (order, product) = await addAsync();
        _shop.Clock.Now = end;
        _shop.Shop.CrashPoints.DoAt(TestCrashPoints.BeforeTransaction, async () => Assert.That(await payAsync(_shop.Two, order), Is.True));

        if (isExpired)
            await expireAsync(_shop.One);
        else
            Assert.That(await OrderShop.AdministratorOn(_shop.One, admin).TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/cancel"),
                Is.EqualTo("409 OrderWrongStatus"));

        Assert.That(((await _shop.OrderAsync(order.Id)).Status, await _shop.StockOfAsync(product)), Is.EqualTo((OrderStatus.Paid, 9)));
        Assert.That(_shop.MailsOf(order), Is.EqualTo(new[] { $"paid {order.Number}", $"seller: new order {order.Number}" }));
    }

    [Test]
    public async Task Goods_come_back_also_when_the_product_is_switched_off()
    {
        var (order, product) = await addAsync();
        await using (var db = _shop.Open())
            await db.Products.Where(p => p.Id == product.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, false).SetProperty(p => p.Price, 1));
        await expireAtAsync(end);
        Assert.That(await _shop.StockOfAsync(product), Is.EqualTo(10));
        await using (var db = _shop.Open())
            Assert.That(await db.Products.Where(p => p.Id == product.Id).Select(p => p.IsActive).SingleAsync(), Is.False);
    }

    [TestCase(int.MaxValue)]
    [TestCase(int.MaxValue - 1)]
    [TestCase(int.MaxValue - 2)]
    [TestCase(int.MaxValue - 3)]
    public async Task The_largest_stock_does_not_stop_a_cancellation(int stock)
    {
        var (order, product) = await addAsync(quantity: 2);
        await using (var db = _shop.Open())
            await db.Products.Where(p => p.Id == product.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, stock));
        await expireAtAsync(end);
        Assert.That((await _shop.OrderAsync(order.Id)).Status, Is.EqualTo(OrderStatus.Canceled));
        Assert.That(await _shop.StockOfAsync(product), Is.EqualTo((int)Math.Min(int.MaxValue, stock + 2L)));
    }

    [Test]
    public async Task The_time_to_pay_ends_at_its_last_moment_and_not_before()
    {
        var (order, product) = await addAsync();
        await expireAtAsync(end.AddMilliseconds(-1));
        Assert.That((await new TestBuyer(_shop, order.AccountId!.Value).GetAsync(order.Id)).CanPay, Is.True);
        Assert.That(_shop.Payments.Closed, Is.Empty);

        await expireAtAsync(end);
        var seen = await _shop.OrderAsync(order.Id);
        Assert.That((seen.Status, seen.CancelReason, seen.CanceledAt), Is.EqualTo((OrderStatus.Canceled, (CancelReason?)CancelReason.Expired, (DateTime?)end)));
        Assert.That(seen.History.Select(e => (e.Actor, e.Note)), Is.EqualTo(new[] { (OrderActor.Shop, "The time to pay was over.") }));
        Assert.That(await _shop.StockOfAsync(product), Is.EqualTo(10));
        Assert.That(_shop.MailsOf(order), Is.EqualTo(new[] { $"expired {order.Number}" }));
    }

    [Test]
    public async Task An_order_that_cannot_be_closed_is_looked_at_again_after_an_hour_and_stops_no_other_one()
    {
        var stuck = new[] { (await addAsync()).Order, (await addAsync()).Order, (await addAsync()).Order };
        var (other, _) = await addAsync();
        _shop.Payments.Answer = id => id == stuck[0].Id ? throw Errors.PaymentUnavailable()
            : id == stuck[1].Id ? CloseResult.PaymentInProgress
            : id == stuck[2].Id ? CloseResult.OtherMode
            : null;

        await expireAtAsync(end);
        Assert.That((await _shop.OrderAsync(other.Id)).Status, Is.EqualTo(OrderStatus.Canceled));
        foreach (var order in stuck)
        {
            var seen = await _shop.OrderAsync(order.Id);
            Assert.That((seen.Status, seen.ReservedUntil), Is.EqualTo((OrderStatus.PendingPayment, (DateTime?)end.AddHours(1))));
        }

        _shop.Payments.Answer = _ => null;
        _shop.Payments.Closed.Clear();
        await expireAtAsync(end.AddHours(1).AddMilliseconds(-1));
        Assert.That(_shop.Payments.Closed, Is.Empty, "nobody asks every minute");
        await expireAtAsync(end.AddHours(1));
        foreach (var order in stuck)
            Assert.That((await _shop.OrderAsync(order.Id)).Status, Is.EqualTo(OrderStatus.Canceled));
    }

    [Test]
    public async Task A_payment_of_another_amount_gets_no_mail_that_nobody_has_paid()
    {
        var (order, _) = await addAsync();
        var cancellation = new OrderCancellation(CancelReason.Expired, PaymentIntentId: null, HasPaidOtherAmount: true);
        Assert.That(await OrderShop.UseAsync<IOrderStateService, bool>(_shop.One, s => s.CancelAsync(order.Id, cancellation, default)), Is.True);
        Assert.That(_shop.MailsOf(order), Is.Empty);
    }

    [Test]
    public async Task An_order_that_has_got_a_payment_is_not_canceled_by_somebody_who_saw_none()
    {
        var (order, product) = await addAsync();
        await using (var db = _shop.Open())
            await db.Orders.Where(o => o.Id == order.Id).ExecuteUpdateAsync(s => s.SetProperty(o => o.PaymentIntentId, $"pi_{order.Number}"));
        Assert.That(await OrderShop.UseAsync<IOrderStateService, bool>(_shop.One,
            s => s.CancelAsync(order.Id, new(CancelReason.Customer, PaymentIntentId: null), default)), Is.False);
        Assert.That(await _shop.StockOfAsync(product), Is.EqualTo(9));
        Assert.That(await OrderShop.UseAsync<IOrderStateService, bool>(_shop.One,
            s => s.CancelAsync(order.Id, new(CancelReason.StripeCanceled, $"pi_{order.Number}"), default)), Is.True);
        Assert.That((await _shop.OrderAsync(order.Id)).History.Single().Actor, Is.EqualTo(OrderActor.Stripe));
    }

    [Test]
    public async Task Another_server_goes_on_when_one_dies_while_it_cancels()
    {
        await using var shop = new OrderShop(type);
        var product = await shop.AddProductAsync(stock: 9);
        var order = await shop.AddOrderAsync(TestRows.Order(product, Guid.NewGuid()));
        shop.Clock.Now = end;
        await shop.Shop.CrashPoints.DieAtAsync(TestCrashPoints.BeforeCommit, () => OrderShop.UseAsync<IExpiredOrderService>(shop.One, s => s.CancelExpiredAsync(default)));
        Assert.That(((await shop.OrderAsync(order.Id)).Status, await shop.StockOfAsync(product)), Is.EqualTo((OrderStatus.PendingPayment, 9)));

        await OrderShop.UseAsync<IExpiredOrderService>(shop.Two, s => s.CancelExpiredAsync(default));
        var seen = await shop.OrderAsync(order.Id);
        Assert.That((seen.Status, seen.History.Count, await shop.StockOfAsync(product)), Is.EqualTo((OrderStatus.Canceled, 1, 10)));
    }

    private async Task expireAtAsync(DateTime at)
    {
        _shop.Clock.Now = at;
        await expireAsync(_shop.One);
    }

    private async Task<string> expireAsync(TestApp server)
    {
        await OrderShop.UseAsync<IExpiredOrderService>(server, s => s.CancelExpiredAsync(default));
        return "expired";
    }

    private Task<bool> payAsync(TestApp server, Order order) =>
        OrderShop.UseAsync<IOrderStateService, bool>(server, s => s.PayAsync(order.Id, new(null, order.Total, "usd"), default));

    /// <summary>An unpaid order that has taken its goods from a stock of 10.</summary>
    private async Task<(Order Order, Product Product)> addAsync(int quantity = 1)
    {
        var product = await _shop.AddProductAsync(stock: 10 - quantity);
        return (await _shop.AddOrderAsync(TestRows.Order(product, Guid.NewGuid(), quantity: quantity)), product);
    }
}
