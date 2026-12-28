using CommonLibraries;
using LetsShop.Common.Authorization;
using LetsShop.Common.Services.Orders;
using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Orders.Models.Refunds;
using LetsShop.Tests.Harness;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Tests.Orders;

/// <summary>The orders of all customers, as administrators find and see them.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class AdminOrderTests(InternalDbType type)
{
    private OrderShop _shop = null!;

    [OneTimeSetUp]
    public void Start() => _shop = new(type);

    [OneTimeTearDown]
    public ValueTask Stop() => _shop?.DisposeAsync() ?? default; // null when this engine is left out

    [Test]
    public async Task Orders_are_found_by_number_email_state_and_attention()
    {
        await using var shop = new OrderShop(type);
        var product = await shop.AddProductAsync();
        var orders = new List<Order>();
        foreach (var email in new[] { "ada@example.com", "Grace.Example@example.org", "ada_b@example.com", "adaxb@example.com" })
            orders.Add(await shop.AddOrderAsync(TestRows.Order(product, Guid.NewGuid(), number: 100_001 + orders.Count, email: email)));
        await using (var db = shop.Open())
            await db.Orders.Where(o => o.Number == 100_002).ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Paid));
        await OrderShop.UseAsync<IOrderAttentionService>(shop.One, s => s.SetAsync(orders[2].Id, "Look at it.", default));

        foreach (var (query, expected) in new (string, long[])[]
        {
            ("", [100_004, 100_003, 100_002, 100_001]), ("count=2", [100_004, 100_003]), ("count=2&offset=2", [100_002, 100_001]),
            ("search=100003", [100_003]), ("search=%23100003", [100_003]), ("search=%20100003%20", [100_003]), ("search=10000", []),
            ("search=GRACE", [100_002]), ("search=example.com", [100_004, 100_003, 100_001]), ("search=a_b", [100_003]), ("search=%25", []),
            ("status=Paid", [100_002]), ("status=PendingPayment&search=ada", [100_004, 100_003, 100_001]), ("status=Shipped", []),
            ("attention=true", [100_003]), ("attention=false", [100_004, 100_003, 100_002, 100_001]), ("attention=true&status=Paid", []),
            ("search=99999999999999999999", [])
        })
        {
            var page = await TestShop.SignIn(shop.One, Guid.NewGuid(), Permission.OrderReader)
                .GetAsync<PaginationDTO<AdminOrderDTO>>($"/api/admin/orders?{query}");
            Assert.That(page.Items.Select(o => o.Number), Is.EqualTo(expected), query);
            if (!query.Contains("count", StringComparison.Ordinal))
                Assert.That(page.TotalItemCount, Is.EqualTo(expected.Length), query);
        }
    }

    [Test]
    public async Task An_order_shows_everything_that_an_administrator_needs()
    {
        var (maker, order) = (Guid.NewGuid(), TestRows.Order(await _shop.AddProductAsync(), Guid.NewGuid()));
        (order.Status, order.RefundedAmount, order.LostAmount, order.PaymentIntentId, order.IsLive) = (OrderStatus.Paid, 100, 50, $"pi_{order.Number}", true);
        await _shop.AddOrderAsync(order);
        await using (var db = _shop.Open())
        {
            db.Refunds.Add(new Refund
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Amount = 100,
                Status = RefundStatus.Succeeded,
                Source = RefundSource.Admin,
                Reason = "One glove was missing",
                CreatedByAccountId = maker,
                CreatedAt = TestRows.Now,
                UpdatedAt = TestRows.Now
            });
            await db.SaveChangesAsync();
        }
        _shop.Names.Names[maker] = "Grace Example";
        _shop.Disputes.Disputes.Add(new()
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            OrderNumber = order.Number,
            Status = "needs_response",
            Reason = "general",
            Amount = 50,
            CreatedAt = TestRows.Now
        });

        var seen = await seeAsync(order);
        Assert.That((seen.Buyer, seen.Email, seen.Address.City, seen.Items.Single().Name), Is.EqualTo(("Ada Example", "ada@example.com", "Springfield", "Warm Gloves")));
        Assert.That(seen.Refunds.Select(r => (r.Amount, r.Reason, r.Administrator)), Is.EqualTo(new[] { (100L, "One glove was missing", "Grace Example") }));
        Assert.That(seen.Disputes.Select(d => d.Status), Is.EqualTo(new[] { "needs_response" }));
        Assert.That((seen.Refundable, seen.PaymentUrl), Is.EqualTo((1449L, $"https://dashboard.stripe.com/payments/pi_{order.Number}")));

        await using (var db = _shop.Open())
            await db.Orders.Where(o => o.Id == order.Id).ExecuteUpdateAsync(s => s.SetProperty(o => o.IsLive, false).SetProperty(o => o.RefundsBlocked, true));
        seen = await seeAsync(order);
        Assert.That((seen.Refundable, seen.PaymentUrl), Is.EqualTo((0L, $"https://dashboard.stripe.com/test/payments/pi_{order.Number}")));
    }

    [TestCase(OrderStatus.PendingPayment, 0)]
    [TestCase(OrderStatus.Paid, 1599)]
    [TestCase(OrderStatus.Shipped, 1599)]
    [TestCase(OrderStatus.Delivered, 1599)]
    [TestCase(OrderStatus.Refunded, 0)]
    [TestCase(OrderStatus.Canceled, 0)]
    public async Task Only_a_paid_order_can_be_paid_back(OrderStatus status, long refundable)
    {
        var order = TestRows.Order(await _shop.AddProductAsync(), Guid.NewGuid());
        order.Status = status;
        await _shop.AddOrderAsync(order);
        var seen = await seeAsync(order);
        Assert.That((seen.Refundable, seen.PaymentUrl), Is.EqualTo((refundable, (string?)null)));
    }

    [Test]
    public async Task Who_may_only_read_changes_nothing_and_no_browser_keeps_an_order()
    {
        var order = await _shop.AddOrderAsync(TestRows.Order(await _shop.AddProductAsync(), Guid.NewGuid()));
        var client = TestShop.SignIn(_shop.One, Guid.NewGuid(), Permission.OrderReader);
        using (var response = await client.GetAsync(new Uri($"/api/admin/orders/{order.Id}", UriKind.Relative)))
            Assert.That((response.IsSuccessStatusCode, response.Headers.CacheControl?.NoStore), Is.EqualTo((true, (bool?)true)));
        foreach (var (method, action) in new[] { ("POST", "ship"), ("PUT", "tracking"), ("POST", "deliver"), ("POST", "cancel"), ("POST", "notes") })
            Assert.That(await client.TryAsync(new(method), $"/api/admin/orders/{order.Id}/{action}", new { text = "Hello" }), Is.EqualTo("403 Forbidden"), action);
        Assert.That((await _shop.OrderAsync(order.Id)).Version, Is.Zero);
    }

    private Task<AdminOrderDTO> seeAsync(Order order) =>
        TestShop.SignIn(_shop.One, Guid.NewGuid(), Permission.OrderReader).GetAsync<AdminOrderDTO>($"/api/admin/orders/{order.Id}");
}
