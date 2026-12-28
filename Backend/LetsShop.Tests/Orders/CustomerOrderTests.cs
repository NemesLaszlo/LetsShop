using CommonLibraries;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Orders.Models.Refunds;
using LetsShop.Tests.Harness;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Tests.Orders;

/// <summary>What customers see of their orders, and that nobody else sees it.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class CustomerOrderTests(InternalDbType type)
{
    private OrderShop _shop = null!;

    [OneTimeSetUp]
    public void Start() => _shop = new(type);

    [OneTimeTearDown]
    public ValueTask Stop() => _shop?.DisposeAsync() ?? default; // null when this engine is left out

    [Test]
    public async Task The_newest_order_is_first_and_every_one_is_on_one_page()
    {
        var product = await _shop.AddProductAsync();
        var buyer = await _shop.AddBuyerAsync();
        var numbers = new List<long>();
        for (var i = 0; i < 5; i++)
            numbers.Insert(0, (await addOrderAsync(TestRows.Order(product, buyer.AccountId))).Number);
        await addOrderAsync(TestRows.Order(product, Guid.NewGuid()));

        var found = new List<long>();
        for (var offset = 0; offset < 6; offset += 2)
        {
            var page = await buyer.Client.GetAsync<PaginationDTO<OrderDTO>>($"/api/orders?count=2&offset={offset}");
            Assert.That((page.TotalItemCount, page.Offset, page.Count), Is.EqualTo((5, offset, 2)));
            Assert.That(page.Items.Select(o => o.Items.Count), Is.All.EqualTo(1));
            found.AddRange(page.Items.Select(o => o.Number));
        }
        Assert.That(found, Is.EqualTo(numbers));
    }

    [Test]
    public async Task Only_the_buyer_sees_an_order_and_nobody_after_the_account_is_gone()
    {
        var order = await addOrderAsync(TestRows.Order(await _shop.AddProductAsync(), Guid.NewGuid()));
        var (buyer, stranger) = (new TestBuyer(_shop, order.AccountId!.Value), new TestBuyer(_shop, Guid.NewGuid()));
        Assert.That((await buyer.GetAsync(order.Id)).Number, Is.EqualTo(order.Number));
        Assert.That(await tryGetAsync(stranger), Is.EqualTo("404 OrderNotFound"));
        Assert.That((await stranger.Client.GetAsync<PaginationDTO<OrderDTO>>("/api/orders")).TotalItemCount, Is.Zero);
        using (var response = await buyer.Client.GetAsync(new Uri($"/api/orders/{order.Id}", UriKind.Relative)))
            Assert.That(response.Headers.CacheControl?.NoStore, Is.True);

        await using (var db = _shop.Open())
            await db.Orders.Where(o => o.Id == order.Id).ExecuteUpdateAsync(s => s.SetProperty(o => o.AccountId, (Guid?)null));
        Assert.That(await tryGetAsync(buyer), Is.EqualTo("404 OrderNotFound"));
        Assert.That(await tryGetAsync(new TestBuyer(_shop, Guid.Empty)), Is.EqualTo("404 OrderNotFound"));
        var kept = await _shop.OrderAsync(order.Id);
        Assert.That((kept.BuyerName, kept.BuyerEmail, kept.ShipLine1, kept.Items.Count), Is.EqualTo(("Ada Example", "ada@example.com", "1 Main Street", 1)));

        Task<string> tryGetAsync(TestBuyer customer) => customer.Client.TryAsync(HttpMethod.Get, $"/api/orders/{order.Id}");
    }

    [Test]
    public async Task The_page_of_an_order_says_what_the_customer_can_do()
    {
        var product = await _shop.AddProductAsync();
        var account = Guid.NewGuid();
        var end = TestRows.Now.AddMinutes(30);
        var cases = new (string Name, Action<Order> Change, PaymentMode Mode, bool IsLive, DateTime At, bool CanPay, bool CanCancel, bool IsReserved)[]
        {
            ("a new one", _ => { }, PaymentMode.Demo, false, TestRows.Now, true, true, true),
            ("a moment before its time is over", _ => { }, PaymentMode.Demo, false, end.AddMilliseconds(-1), true, true, true),
            ("its time is over", _ => { }, PaymentMode.Demo, false, end, false, true, true),
            ("nine tries failed", o => o.FailedPayments = 9, PaymentMode.Demo, false, TestRows.Now, true, true, true),
            ("ten tries failed", o => o.FailedPayments = 10, PaymentMode.Demo, false, TestRows.Now, false, true, true),
            ("a bank is at work", o => o.IsPaymentProcessing = true, PaymentMode.Demo, false, TestRows.Now, false, false, false),
            ("the shop has keys now", _ => { }, PaymentMode.Stripe, false, TestRows.Now, false, true, true),
            ("the shop has no payments now", _ => { }, PaymentMode.NotConfigured, false, TestRows.Now, false, true, true),
            ("paid", o => (o.Status, o.ReservedUntil) = (OrderStatus.Paid, null), PaymentMode.Demo, false, TestRows.Now, false, false, false),
            ("canceled", o => o.Status = OrderStatus.Canceled, PaymentMode.Demo, false, TestRows.Now, false, false, false)
        };
        try
        {
            foreach (var (name, change, mode, isLive, at, canPay, canCancel, isReserved) in cases)
            {
                var order = TestRows.Order(product, account);
                change(order);
                await addOrderAsync(order);
                (_shop.Mode.Mode, _shop.Mode.IsLive, _shop.Clock.Now) = (mode, isLive, at);
                var seen = await new TestBuyer(_shop, account).GetAsync(order.Id);
                Assert.That((seen.CanPay, seen.CanCancel, seen.ReservedUntil != null), Is.EqualTo((canPay, canCancel, isReserved)), name);
            }
        }
        finally
        {
            (_shop.Mode.Mode, _shop.Mode.IsLive, _shop.Clock.Now) = (PaymentMode.Demo, false, TestRows.Now);
        }
    }

    [TestCase(null, true, true, true)]
    [TestCase(false, false, true, true)]
    [TestCase(false, true, false, true)]
    [TestCase(true, true, true, true)]
    [TestCase(true, false, false, false)]
    public async Task An_order_belongs_to_the_keys_with_which_its_payment_was_made(bool? isLive, bool shopIsLive, bool canPay, bool canCancel)
    {
        var placed = TestRows.Order(await _shop.AddProductAsync(), Guid.NewGuid());
        await addOrderAsync(placed);
        await using (var db = _shop.Open())
            await db.Orders.Where(o => o.Id == placed.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.PaymentKind, PaymentKind.Stripe).SetProperty(o => o.IsLive, isLive));
        (_shop.Mode.Mode, _shop.Mode.IsLive) = (PaymentMode.Stripe, shopIsLive);
        try
        {
            var seen = await new TestBuyer(_shop, placed.AccountId!.Value).GetAsync(placed.Id);
            Assert.That((seen.CanPay, seen.CanCancel, seen.IsDemo), Is.EqualTo((canPay, canCancel, false)));
        }
        finally
        {
            (_shop.Mode.Mode, _shop.Mode.IsLive) = (PaymentMode.Demo, false);
        }
    }

    [Test]
    public async Task Refunds_are_on_the_page_without_what_administrators_wrote()
    {
        var order = TestRows.Order(await _shop.AddProductAsync(), Guid.NewGuid());
        order.RefundedAmount = 100;
        await addOrderAsync(order);
        await using (var db = _shop.Open())
        {
            db.Refunds.Add(TestRows.Refund(order));
            await db.SaveChangesAsync();
        }
        var client = new TestBuyer(_shop, order.AccountId!.Value).Client;
        var seen = await client.GetAsync<OrderDTO>($"/api/orders/{order.Id}");
        Assert.That(seen.Refunds.Select(r => (r.Amount, r.Status)), Is.EqualTo(new[] { (100L, RefundStatus.Pending) }));
        Assert.That(await client.GetStringAsync(new Uri($"/api/orders/{order.Id}", UriKind.Relative)), Does.Not.Contain("One glove was missing"));
    }

    private async Task<Order> addOrderAsync(Order order)
    {
        await using var db = _shop.Open();
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }
}
