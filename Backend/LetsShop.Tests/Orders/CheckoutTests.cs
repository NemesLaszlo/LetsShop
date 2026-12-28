using System.Text.Json.Nodes;
using LetsShop.Common.Services.Payments;
using LetsShop.Database;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Services.Checkout;
using LetsShop.Tests.Harness;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Tests.Orders;

/// <summary>From the basket to the order: what is taken, what is refused, and what two requests do at the same moment.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class CheckoutTests(DbType type)
{
    private OrderShop _shop = null!;
    private DeliveryMethod _delivery = null!;

    [OneTimeSetUp]
    public async Task Start()
    {
        _shop = new(type);
        _delivery = await _shop.AddDeliveryMethodAsync();
    }

    [SetUp]
    public void Reset()
    {
        _shop.Payments.Answer = CloseResult.Closed;
        _shop.Payments.Closed.Clear();
        (_shop.Mode.Mode, _shop.Mode.IsLive) = (PaymentMode.Demo, false);
    }

    [OneTimeTearDown]
    public ValueTask Stop() => _shop?.DisposeAsync() ?? default; // null when this engine is left out

    [Test]
    public async Task An_order_holds_its_goods_and_has_copies_of_everything()
    {
        var (gloves, hat) = (await _shop.AddProductAsync(stock: 5), await _shop.AddProductAsync(stock: 3, price: 2500));
        var buyer = await _shop.AddBuyerAsync((hat, 1), (gloves, 2));
        _shop.Names.Names[buyer.AccountId] = "Ada from the account";
        var placed = await buyer.OrderAsync(TestBuyer.Input(_delivery, 5198));

        Assert.That((placed.Status, placed.Subtotal, placed.DeliveryPrice, placed.Total), Is.EqualTo((OrderStatus.PendingPayment, 4698L, 500L, 5198L)));
        Assert.That(placed.Items.Select(i => (i.ProductId, i.Name, i.Brand, i.UnitPrice, i.Quantity)),
            Is.EqualTo(new[] { (hat.Id, "Warm Gloves", "Peak", 2500L, 1), (gloves.Id, "Warm Gloves", "Peak", 1099L, 2) }), "in the order of the basket");
        Assert.That((placed.Address.FirstName, placed.Address.LastName, placed.Address.Line2), Is.EqualTo(("Ada", "Example", (string?)null)));
        Assert.That((placed.DeliveryMethod, placed.DeliveryTime, placed.Email, placed.IsDemo), Is.EqualTo(("Standard", "3 to 5 days", "ada@example.com", true)));
        Assert.That((placed.CanPay, placed.CanCancel, placed.ReservedUntil), Is.EqualTo((true, true, (DateTime?)TestRows.Now.AddMinutes(30))));
        Assert.That((await _shop.StockOfAsync(gloves), await _shop.StockOfAsync(hat)), Is.EqualTo((3, 2)));
        Assert.That(await buyer.BasketAsync(), Is.Empty);

        var row = await _shop.OrderAsync(placed.Id);
        Assert.That((row.Number, row.BuyerName, row.PaymentKind, row.Currency, row.PaidAt), Is.EqualTo((placed.Number, "Ada from the account", PaymentKind.Demo, "usd", (DateTime?)null)));
        Assert.That(row.History.Select(e => (e.Type, e.Actor, e.CreatedAt)), Is.EqualTo(new[] { (OrderEventType.Created, OrderActor.Customer, TestRows.Now) }));
        Assert.That(row.Items.Select(i => i.TypeName), Is.All.EqualTo("Gloves"));

        // Later changes are for later orders.
        await using var db = _shop.Open();
        await db.Products.Where(p => p.Id == hat.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, 9999).SetProperty(p => p.Name, "Other"));
        Assert.That((await buyer.GetAsync(placed.Id)).Items.Select(i => (i.Name, i.UnitPrice)), Is.EqualTo(new[] { ("Warm Gloves", 2500L), ("Warm Gloves", 1099L) }));
    }

    [Test]
    public async Task Two_buyers_of_the_last_one_make_one_order()
    {
        var gloves = await _shop.AddProductAsync(stock: 1);
        var buyers = new[] { await _shop.AddBuyerAsync((gloves, 1)), await _shop.AddBuyerAsync((gloves, 1)) };
        // Both have read their basket, and wait for the product until this test lets them go on.
        var outcomes = await _shop.WhileAsync(db => touchAsync(db, gloves),
            () => buyers[0].TryOrderAsync(TestBuyer.Input(_delivery, 1599)), () => buyers[1].TryOrderAsync(TestBuyer.Input(_delivery, 1599), onTwo: true));
        Assert.That(outcomes, Is.EquivalentTo(new[] { "200", "409 NotEnoughStock" }));
        Assert.That(await _shop.StockOfAsync(gloves), Is.Zero);
        var second = buyers[Array.IndexOf(outcomes, "409 NotEnoughStock")];
        Assert.That(await second.BasketAsync(), Is.EqualTo(new[] { (gloves.Id, 1) }), "the basket stays as it was");
        Assert.That(await refusalAsync(second, 1599), Is.EqualTo(("NotEnoughStock", $$"""{"productId":"{{gloves.Id}}","available":0}""")));
    }

    [Test]
    public async Task The_same_checkout_twice_at_once_is_one_order()
    {
        var gloves = await _shop.AddProductAsync();
        var buyer = await _shop.AddBuyerAsync((gloves, 2));
        var input = TestBuyer.Input(_delivery, 2698);
        var placed = await _shop.WhileAsync(db => touchAsync(db, gloves), () => buyer.OrderAsync(input), () => buyer.OrderAsync(input, onTwo: true));
        Assert.That(placed[0].Id, Is.EqualTo(placed[1].Id));
        Assert.That((await buyer.OrderAsync(input)).Id, Is.EqualTo(placed[0].Id), "and once more");
        Assert.That((await buyer.CountOrdersAsync(), await _shop.StockOfAsync(gloves)), Is.EqualTo((1, 8)));
        Assert.That(_shop.Payments.Closed, Is.Empty);
    }

    [Test]
    public async Task Two_checkouts_of_an_account_at_once_are_one_order()
    {
        var gloves = await _shop.AddProductAsync();
        var buyer = await _shop.AddBuyerAsync((gloves, 2));
        var outcomes = await _shop.WhileAsync(db => touchAsync(db, gloves),
            () => buyer.TryOrderAsync(TestBuyer.Input(_delivery, 2698)), () => buyer.TryOrderAsync(TestBuyer.Input(_delivery, 2698), onTwo: true));
        Assert.That(outcomes, Is.EquivalentTo(new[] { "200", "409 BasketEmpty" }));
        Assert.That((await buyer.CountOrdersAsync(), await _shop.StockOfAsync(gloves)), Is.EqualTo((1, 8)));
        Assert.That(_shop.Payments.Closed, Is.Empty, "the first order stays");
    }

    [Test]
    public async Task A_new_checkout_cancels_the_unpaid_order_before_it()
    {
        var gloves = await _shop.AddProductAsync(stock: 2);
        var buyer = await _shop.AddBuyerAsync((gloves, 2));
        var first = await buyer.OrderAsync(TestBuyer.Input(_delivery, 2698));
        await buyer.FillBasketAsync((gloves, 2));
        Assert.That(await buyer.TryOrderAsync(TestBuyer.Input(_delivery, 1)), Is.EqualTo("409 TotalChanged"));
        Assert.That(_shop.Payments.Closed, Is.Empty, "a refused checkout cancels nothing");

        // The goods of the first order are the ones that the second one needs.
        var second = await buyer.OrderAsync(TestBuyer.Input(_delivery, 2698));
        Assert.That(_shop.Payments.Closed, Is.EqualTo(new[] { (first.Id, CancelReason.NewCheckout, (Guid?)null) }));
        Assert.That((await buyer.GetAsync(first.Id)).Status, Is.EqualTo(OrderStatus.Canceled));
        Assert.That((second.Status, await _shop.StockOfAsync(gloves)), Is.EqualTo((OrderStatus.PendingPayment, 0)));
    }

    [TestCase(CloseResult.PaymentInProgress)]
    [TestCase(CloseResult.OtherMode)]
    public async Task An_unpaid_order_that_nobody_can_cancel_now_does_not_stop_the_next(CloseResult answer)
    {
        var gloves = await _shop.AddProductAsync();
        var buyer = await _shop.AddBuyerAsync((gloves, 1));
        var first = await buyer.OrderAsync(TestBuyer.Input(_delivery, 1599));
        await buyer.FillBasketAsync((gloves, 1));
        _shop.Payments.Answer = answer;
        var second = await buyer.OrderAsync(TestBuyer.Input(_delivery, 1599));
        Assert.That(_shop.Payments.Closed, Has.Count.EqualTo(1));
        Assert.That((await buyer.GetAsync(first.Id)).Status, Is.EqualTo(OrderStatus.PendingPayment));

        // Once the shop knows that a bank is at work, nobody is asked any more.
        await using (var db = _shop.Open())
            await db.Orders.Where(o => o.AccountId == buyer.AccountId).ExecuteUpdateAsync(s => s.SetProperty(o => o.IsPaymentProcessing, true));
        await buyer.FillBasketAsync((gloves, 1));
        await buyer.OrderAsync(TestBuyer.Input(_delivery, 1599));
        Assert.That(_shop.Payments.Closed, Has.Count.EqualTo(1));
        var waiting = await buyer.GetAsync(second.Id);
        Assert.That((waiting.CanPay, waiting.CanCancel, waiting.ReservedUntil), Is.EqualTo((false, false, (DateTime?)null)));
        Assert.That(await _shop.StockOfAsync(gloves), Is.EqualTo(7));
    }

    [Test]
    public async Task An_unpaid_order_that_never_goes_away_ends_the_checkout()
    {
        var gloves = await _shop.AddProductAsync();
        var buyer = await _shop.AddBuyerAsync((gloves, 1));
        await buyer.OrderAsync(TestBuyer.Input(_delivery, 1599));
        await buyer.FillBasketAsync((gloves, 1));
        _shop.Payments.Answer = CloseResult.NotUnpaid; // and it is unpaid all the same
        Assert.That(await buyer.TryOrderAsync(TestBuyer.Input(_delivery, 1599)), Is.EqualTo("409 CheckoutBusy"));
        Assert.That(_shop.Payments.Closed, Has.Count.EqualTo(3));
        Assert.That((await buyer.CountOrdersAsync(), await _shop.StockOfAsync(gloves)), Is.EqualTo((1, 9)));
    }

    [Test]
    public async Task A_checkout_that_has_an_order_never_gives_another_one()
    {
        var gloves = await _shop.AddProductAsync();
        var buyer = await _shop.AddBuyerAsync((gloves, 1));
        var checkout = Guid.NewGuid();
        var placed = await buyer.OrderAsync(TestBuyer.Input(_delivery, 1599, checkout));
        await buyer.FillBasketAsync((gloves, 1));
        Assert.That(await buyer.TryOrderAsync(TestBuyer.Input(_delivery, 1600, checkout)), Is.EqualTo("409 CheckoutUsed"), "another total");
        await using var db = _shop.Open();
        foreach (var status in Enum.GetValues<OrderStatus>())
        {
            await db.Orders.Where(o => o.Id == placed.Id).ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, status));
            Assert.That(await buyer.TryOrderAsync(TestBuyer.Input(_delivery, 1599, checkout)),
                Is.EqualTo(status == OrderStatus.PendingPayment ? "200" : "409 CheckoutUsed"), $"{status}");
        }
        Assert.That(await buyer.CountOrdersAsync(), Is.EqualTo(1));

        // The browser chose the id. Somebody else with the same one has an order of their own.
        Assert.That(await (await _shop.AddBuyerAsync((gloves, 1))).TryOrderAsync(TestBuyer.Input(_delivery, 1599, checkout)), Is.EqualTo("200"));
    }

    [Test]
    public async Task What_changed_since_the_page_was_loaded_is_told_before_the_order()
    {
        var (gloves, hat) = (await _shop.AddProductAsync(), await _shop.AddProductAsync());
        var delivery = await _shop.AddDeliveryMethodAsync();
        var buyer = await _shop.AddBuyerAsync((gloves, 2), (hat, 1));
        await using var db = _shop.Open();

        await db.Products.Where(p => p.Id == gloves.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, 1199));
        Assert.That(await refusalAsync(buyer, 3797, delivery), Is.EqualTo(("TotalChanged", """{"total":3997}""")));
        await db.DeliveryMethods.Where(m => m.Id == delivery.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Price, 600));
        Assert.That(await refusalAsync(buyer, 3997, delivery), Is.EqualTo(("TotalChanged", """{"total":4097}""")));
        await db.Products.Where(p => p.Id == gloves.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, 1));
        Assert.That(await refusalAsync(buyer, 4097, delivery), Is.EqualTo(("NotEnoughStock", $$"""{"productId":"{{gloves.Id}}","available":1}""")));
        await db.DeliveryMethods.Where(m => m.Id == delivery.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.IsActive, false));
        Assert.That((await refusalAsync(buyer, 4097, delivery)).Code, Is.EqualTo("DeliveryMethodNotFound"));
        await db.Products.Where(p => p.Id == gloves.Id || p.Id == hat.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, false));
        var (code, details) = await refusalAsync(buyer, 4097);
        Assert.That((code, JsonNode.Parse(details)!["productIds"]!.AsArray().Select(id => (Guid)id!)),
            Is.EqualTo(("ProductUnavailable", new[] { gloves.Id, hat.Id })));

        Assert.That((await buyer.CountOrdersAsync(), await _shop.StockOfAsync(gloves), await _shop.StockOfAsync(hat)), Is.EqualTo((0, 1, 10)));
        Assert.That(await buyer.BasketAsync(), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task A_change_in_the_moment_of_the_order_is_told_too()
    {
        foreach (var (change, code, details) in new (Action<Product>, string, Func<Product, string>)[]
        {
            (p => p.Price = 1299, "TotalChanged", _ => """{"total":1799}"""),
            (p => p.IsActive = false, "ProductUnavailable", p => $$"""{"productIds":["{{p.Id}}"]}"""),
            (p => p.Stock = 0, "NotEnoughStock", p => $$"""{"productId":"{{p.Id}}","available":0}""")
        })
        {
            var gloves = await _shop.AddProductAsync();
            var buyer = await _shop.AddBuyerAsync((gloves, 1));
            var refused = await _shop.WhileAsync(async db =>
            {
                change(await db.Products.SingleAsync(p => p.Id == gloves.Id));
                await db.SaveChangesAsync();
            }, () => refusalAsync(buyer, 1599));
            Assert.That(refused.Single(), Is.EqualTo((code, details(gloves))));
            Assert.That(await buyer.CountOrdersAsync(), Is.Zero);
        }
    }

    [Test]
    public async Task What_another_tab_puts_in_during_the_order_stays_in_the_basket()
    {
        var (gloves, hat) = (await _shop.AddProductAsync(), await _shop.AddProductAsync());
        var buyer = await _shop.AddBuyerAsync((gloves, 1));
        Task<string>? added = null;
        _shop.Shop.CrashPoints.DoAt(OrderPlacementService.StockTaken, async () =>
        {
            added = buyer.Client.TryAsync(HttpMethod.Post, "/api/basket/items", new { productId = hat.Id, quantity = 3 });
            await Task.Delay(TimeSpan.FromMilliseconds(500));
        });
        var placed = await buyer.OrderAsync(TestBuyer.Input(_delivery, 1599), onTwo: true);
        Assert.That(await added!, Is.EqualTo("200"));
        Assert.That(placed.Items.Select(i => i.ProductId), Is.EqualTo(new[] { gloves.Id }));
        Assert.That(await buyer.BasketAsync(), Is.EqualTo(new[] { (hat.Id, 3) }));
    }

    [Test]
    public async Task Baskets_with_the_same_products_in_another_order_do_not_wait_for_each_other_forever()
    {
        var (gloves, hat) = (await _shop.AddProductAsync(stock: 100), await _shop.AddProductAsync(stock: 100));
        for (var round = 0; round < 10; round++)
        {
            var (first, second) = (await _shop.AddBuyerAsync((gloves, 1), (hat, 1)), await _shop.AddBuyerAsync((hat, 1), (gloves, 1)));
            var numbers = await Task.WhenAll(Task.Run(() => first.OrderAsync(TestBuyer.Input(_delivery, 2698))),
                Task.Run(() => second.OrderAsync(TestBuyer.Input(_delivery, 2698), onTwo: true)));
            Assert.That(numbers.Select(o => o.Number), Is.Unique);
        }
        Assert.That((await _shop.StockOfAsync(gloves), await _shop.StockOfAsync(hat)), Is.EqualTo((80, 80)));
    }

    [Test]
    public async Task A_server_that_dies_after_it_took_the_goods_changes_nothing()
    {
        await using var shop = new OrderShop(type);
        var (gloves, delivery) = (await shop.AddProductAsync(), await shop.AddDeliveryMethodAsync());
        var buyer = await shop.AddBuyerAsync((gloves, 4));
        var input = TestBuyer.Input(delivery, 4896);
        shop.Shop.CrashPoints.DieAt(OrderPlacementService.StockTaken);
        _ = buyer.OrderAsync(input).ContinueWith(dead => dead.Exception, TaskScheduler.Default);
        await shop.Shop.CrashPoints.Reached.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.That((await shop.StockOfAsync(gloves), await buyer.CountOrdersAsync()), Is.EqualTo((10, 0)));
        Assert.That(await buyer.BasketAsync(), Has.Length.EqualTo(1));
        Assert.That((await buyer.OrderAsync(input, onTwo: true)).Number, Is.EqualTo(100_001), "the number was not used either");
        Assert.That(await shop.StockOfAsync(gloves), Is.EqualTo(6));
    }

    [Test]
    public async Task What_cannot_be_ordered_is_refused_and_changes_nothing()
    {
        var gloves = await _shop.AddProductAsync();
        var buyer = await _shop.AddBuyerAsync((gloves, 1));
        var stranger = await (await _shop.AddBuyerAsync()).Client.CallAsync<JsonObject>(HttpMethod.Post, "/api/addresses", TestBuyer.Address());
        var foreign = (Guid)stranger["id"]!;
        var both = new { checkoutId = Guid.NewGuid(), email = "a@example.com", addressId = foreign, address = TestBuyer.Address(), deliveryMethodId = _delivery.Id, expectedTotal = 1599 };
        var neither = new { checkoutId = Guid.NewGuid(), email = "a@example.com", deliveryMethodId = _delivery.Id, expectedTotal = 1599 };
        var noEmail = new { checkoutId = Guid.NewGuid(), email = "a b", address = TestBuyer.Address(), deliveryMethodId = _delivery.Id, expectedTotal = 1599 };
        foreach (var (input, outcome) in new (object, string)[]
        {
            (TestBuyer.Input(_delivery, 1599, country: "CA"), "409 CountryNotServed"),
            (TestBuyer.Input(_delivery, 1599, addressId: foreign), "404 AddressNotFound"),
            (TestBuyer.Input(TestRows.DeliveryMethod(), 1599), "404 DeliveryMethodNotFound"),
            (both, "400 InvalidInput"), (neither, "400 InvalidInput"), (noEmail, "400 InvalidInput")
        })
            Assert.That(await buyer.TryOrderAsync(input), Is.EqualTo(outcome));

        _shop.Mode.Mode = PaymentMode.NotConfigured;
        Assert.That(await buyer.TryOrderAsync(TestBuyer.Input(_delivery, 1599)), Is.EqualTo("409 PaymentsNotConfigured"));
        _shop.Mode.Mode = PaymentMode.Demo;
        Assert.That(await new TestBuyer(_shop, Guid.NewGuid()).TryOrderAsync(TestBuyer.Input(_delivery, 1599)), Is.EqualTo("409 BasketEmpty"));
        var expensive = await _shop.AddProductAsync(stock: 99, price: 99_999_999);
        var rich = await _shop.AddBuyerAsync((expensive, 1));
        Assert.That(await rich.TryOrderAsync(TestBuyer.Input(_delivery, 100_000_499)), Is.EqualTo("400 InvalidInput"), "more than a payment can be");

        Assert.That((await buyer.CountOrdersAsync(), await _shop.StockOfAsync(gloves), await _shop.StockOfAsync(expensive)), Is.EqualTo((0, 10, 99)));
        Assert.That(await buyer.BasketAsync(), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task The_address_of_an_order_is_saved_if_asked_and_if_there_is_room()
    {
        var gloves = await _shop.AddProductAsync(stock: 50);
        var buyer = await _shop.AddBuyerAsync((gloves, 1));
        Assert.That(await buyer.TryOrderAsync(TestBuyer.Input(_delivery, 1599)), Is.EqualTo("200"));
        Assert.That(await addressesAsync(), Is.Empty, "nobody asked for it");
        for (var before = 0; before < 12; before++)
        {
            // From the ninth on. Each order cancels the one before, which gives its goods back.
            if (before < 9)
            {
                await buyer.Client.CallAsync<JsonObject>(HttpMethod.Post, "/api/addresses", TestBuyer.Address(line1: $"{before} Main Street"));
                continue;
            }
            await buyer.FillBasketAsync((gloves, 1));
            Assert.That(await buyer.TryOrderAsync(TestBuyer.Input(_delivery, 1599, save: true)), Is.EqualTo("200"));
            Assert.That(await addressesAsync(), Has.Count.EqualTo(10));
        }
        await buyer.FillBasketAsync((gloves, 1));
        var saved = (Guid)(await addressesAsync())[3]!["id"]!;
        var placed = await buyer.OrderAsync(TestBuyer.Input(_delivery, 1599, addressId: saved, save: true));
        Assert.That(placed.Address.Line1, Is.EqualTo("3 Main Street"));

        Task<JsonArray> addressesAsync() => buyer.Client.GetAsync<JsonArray>("/api/addresses");
    }

    [Test]
    public async Task An_order_is_paid_in_the_way_that_the_shop_had_when_it_was_placed()
    {
        var gloves = await _shop.AddProductAsync();
        var buyer = await _shop.AddBuyerAsync((gloves, 1));
        _shop.Mode.Mode = PaymentMode.Stripe;
        var placed = await buyer.OrderAsync(TestBuyer.Input(_delivery, 1599));
        Assert.That((placed.IsDemo, placed.CanPay), Is.EqualTo((false, true)));
        _shop.Mode.Mode = PaymentMode.Demo;
        Assert.That((await buyer.GetAsync(placed.Id)).CanPay, Is.False);
    }

    // A change that changes nothing, but holds the row.
    private static Task<int> touchAsync(AppDb db, Product product) =>
        db.Products.Where(p => p.Id == product.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.UpdatedAt, TestRows.Now.AddMinutes(-1)));

    private async Task<(string Code, string Details)> refusalAsync(TestBuyer buyer, long total, DeliveryMethod? delivery = null)
    {
        using var response = await buyer.Client.SendAsync(new(HttpMethod.Post, "/api/orders")
        {
            Content = System.Net.Http.Json.JsonContent.Create(TestBuyer.Input(delivery ?? _delivery, total))
        });
        var error = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        return ($"{error["error"]}", error["details"]?.ToJsonString() ?? "");
    }
}
