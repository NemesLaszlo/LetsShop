using System.Data.Common;
using LetsShop.Common.Settings;
using LetsShop.Database;
using LetsShop.Services.Baskets.Models;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Orders.Models.Counters;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Refunds;
using LetsShop.Services.Payments.Models.Disputes;
using LetsShop.Services.Payments.Models.Events;
using LetsShop.Tests.Harness;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace LetsShop.Tests.Database;

/// <summary>What the database itself refuses, whatever goes wrong in the code.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class TableRulesTests(InternalDbType type)
{
    private TestEngineDatabase _database = null!;
    private Product _product = null!;
    private Basket _basket = null!;
    private Order _order = null!;
    private Refund _refund = null!;

    [OneTimeSetUp]
    public async Task Migrate()
    {
        _database = new TestEngineDatabase(type);
        await _database.MigrateAsync();
        _product = TestRows.Product();
        _basket = TestRows.Basket();
        _basket.Items.Add(new() { BasketId = _basket.Id, ProductId = _product.Id, Quantity = 1 });
        _order = TestRows.Order(_product);
        _refund = TestRows.Refund(_order);
        await using var db = _database.Open();
        db.AddRange(_product, _basket, _order, _refund, TestRows.DeliveryMethod());
        await db.SaveChangesAsync();
    }

    [OneTimeTearDown]
    public async Task Delete()
    {
        if (_database != null) // null when this engine is left out
            await _database.DisposeAsync();
    }

    [Test]
    public async Task Every_unique_rule_refuses_a_second_row()
    {
        // Two calls give rows that are the same in these columns and in no other unique one.
        var (account, checkout, basket) = (Guid.NewGuid(), Guid.NewGuid(), TestRows.Basket());
        await saveAsync(basket);
        var rows = new Dictionary<string, Func<object>>
        {
            ["Baskets: AccountId"] = () => TestRows.Basket(accountId: account),
            ["Baskets: GuestKeyHash"] = () => TestRows.Basket(guestKeyHash: "same"),
            ["BasketItems: BasketId, ProductId"] = () => new BasketItem { BasketId = basket.Id, ProductId = _product.Id, Quantity = 1 },
            ["Brands: NameKey"] = () => TestRows.Brand("same"),
            ["Counters: Name"] = () => new Counter { Name = "same", Value = 1 },
            ["Disputes: StripeDisputeId"] = () => new Dispute
            {
                OrderId = _order.Id,
                StripeDisputeId = "dp_same",
                StripeStatus = "needs_response",
                Amount = 1,
                Currency = "usd",
                Reason = "general",
                IsChargeRefundable = false,
                CreatedAt = TestRows.Now,
                UpdatedAt = TestRows.Now
            },
            ["Orders: AccountId, CheckoutId"] = () => TestRows.Order(_product, account, checkoutId: checkout),
            ["Orders: Number"] = () => TestRows.Order(_product, number: 1),
            ["Orders: PaymentIntentId"] = () => with(TestRows.Order(_product), order => order.PaymentIntentId = "pi_same"),
            ["ProductTypes: NameKey"] = () => TestRows.ProductType("same"),
            ["Refunds: StripeRefundId"] = () => with(TestRows.Refund(_order), refund => refund.StripeRefundId = "re_same"),
            ["StripeEvents: StripeEventId"] = () => new StripeEvent
            {
                StripeEventId = "evt_same",
                Type = "payment_intent.succeeded",
                ObjectId = "pi_1",
                IsLive = false,
                EventCreated = TestRows.Now,
                ReceivedAt = TestRows.Now,
                NextTryAt = TestRows.Now
            }
        };
        Assert.That(rows.Keys, Is.EquivalentTo(tables().SelectMany(t => t.GetIndexes()).Where(i => i.IsUnique)
            .Select(i => $"{i.DeclaringEntityType.GetTableName()}: {string.Join(", ", i.Properties.Select(p => p.Name))}")), "a new rule needs a line here");
        Assert.Multiple(() =>
        {
            foreach (var (rule, row) in rows)
            {
                Assert.That(() => saveAsync(row()), Throws.Nothing, rule);
                Assert.That(() => saveAsync(row()), Throws.TypeOf<DbUpdateException>().With.InnerException.Message.Contains("unique").IgnoreCase
                    .Or.InnerException.Message.Contains("duplicate").IgnoreCase, rule);
            }
        });
    }

    [Test]
    public async Task Rows_without_a_value_do_not_count_as_the_same()
    {
        var checkout = Guid.NewGuid();
        await saveAsync(TestRows.Basket(accountId: Guid.NewGuid()), TestRows.Basket(accountId: Guid.NewGuid()), TestRows.Basket(guestKeyHash: "one"),
            TestRows.Basket(guestKeyHash: "two"));
        // The accounts of both were deleted.
        await saveAsync(TestRows.Order(_product, checkoutId: checkout), TestRows.Order(_product, checkoutId: checkout));
    }

    [Test]
    public void Every_check_refuses_a_wrong_number()
    {
        var changes = new Dictionary<string, Func<AppDb, Task<int>>>
        {
            ["CK_BasketItems_Quantity"] = db => db.BasketItems.ExecuteUpdateAsync(s => s.SetProperty(i => i.Quantity, 0)),
            ["CK_DeliveryMethods_Price"] = db => db.DeliveryMethods.ExecuteUpdateAsync(s => s.SetProperty(m => m.Price, -1)),
            ["CK_OrderItems_Quantity"] = db => db.OrderItems.ExecuteUpdateAsync(s => s.SetProperty(i => i.Quantity, 0)),
            ["CK_OrderItems_UnitPrice"] = db => db.OrderItems.ExecuteUpdateAsync(s => s.SetProperty(i => i.UnitPrice, 0)),
            ["CK_Orders_LostAmount"] = db => db.Orders.ExecuteUpdateAsync(s => s.SetProperty(o => o.LostAmount, -1)),
            // Neither of the two is above the total.
            ["CK_Orders_MoneyBack"] = db => db.Orders.ExecuteUpdateAsync(s => s.SetProperty(o => o.RefundedAmount, o => o.Total).SetProperty(o => o.LostAmount, 1)),
            ["CK_Orders_RefundedAmount"] = db => db.Orders.ExecuteUpdateAsync(s => s.SetProperty(o => o.RefundedAmount, -1)),
            ["CK_Orders_Total"] = db => db.Orders.ExecuteUpdateAsync(s => s.SetProperty(o => o.Total, o => o.Total + 1)),
            ["CK_Products_Price"] = db => db.Products.ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, 0)),
            ["CK_Products_Stock"] = db => db.Products.ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - 11)),
            ["CK_Refunds_Amount"] = db => db.Refunds.ExecuteUpdateAsync(s => s.SetProperty(r => r.Amount, 0))
        };
        Assert.That(changes.Keys, Is.EquivalentTo(tables().SelectMany(t => t.GetCheckConstraints()).Select(c => c.ModelName)), "a new rule needs a line here");
        Assert.Multiple(() =>
        {
            foreach (var (rule, change) in changes)
                Assert.That(async () =>
                {
                    await using var db = _database.Open();
                    await change(db);
                }, Throws.InstanceOf<DbException>().With.Message.Contains(rule), rule);
        });
    }

    [Test]
    public async Task All_of_the_money_can_go_back_and_not_more()
    {
        var order = TestRows.Order(_product);
        await saveAsync(order);
        await using var db = _database.Open();
        var row = db.Orders.Where(o => o.Id == order.Id);
        Assert.That(await row.ExecuteUpdateAsync(s => s.SetProperty(o => o.RefundedAmount, order.Total)), Is.EqualTo(1));
        Assert.That(() => row.ExecuteUpdateAsync(s => s.SetProperty(o => o.RefundedAmount, order.Total + 1)),
            Throws.InstanceOf<DbException>().With.Message.Contains("CK_Orders_MoneyBack"));
    }

    [Test]
    public async Task The_last_one_in_stock_is_sold_once()
    {
        var product = TestRows.Product(stock: 1);
        await saveAsync(product);
        var sold = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
        {
            await using var db = _database.Open();
            return await db.Products.Where(p => p.Id == product.Id && p.Stock >= 1).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - 1));
        })));
        Assert.That(sold, Is.EquivalentTo(new[] { 1, 0, 0, 0, 0, 0, 0, 0 }));
    }

    [Test]
    public async Task A_change_that_finds_its_row_reports_one()
    {
        var order = TestRows.Order(_product);
        await saveAsync(order);
        await using var db = _database.Open();
        var unpaid = db.Orders.Where(o => o.Id == order.Id && o.Status == OrderStatus.PendingPayment);
        // Nothing but the version is another value.
        Assert.That(await unpaid.ExecuteUpdateAsync(s => s.SetProperty(o => o.FailedPayments, 0).SetProperty(o => o.Version, o => o.Version + 1)), Is.EqualTo(1));
        Assert.That(await unpaid.ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Paid).SetProperty(o => o.Version, o => o.Version + 1)), Is.EqualTo(1));
        Assert.That(await unpaid.ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Paid).SetProperty(o => o.Version, o => o.Version + 1)), Is.Zero);
    }

    [Test]
    public void Every_name_of_an_enum_fits_into_its_column()
    {
        var columns = tables().SelectMany(t => t.GetProperties())
            .Select(p => (Column: $"{p.DeclaringType.ClrType.Name}.{p.Name}", Enum: Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType, Length: p.GetMaxLength()))
            .Where(p => p.Enum.IsEnum).ToArray();
        Assert.That(columns, Is.Not.Empty);
        Assert.That(columns.Where(c => c.Length == null || Enum.GetNames(c.Enum).Max(name => name.Length) > c.Length).Select(c => c.Column), Is.Empty);
    }

    private IReadOnlyList<IEntityType> tables()
    {
        using var db = _database.Open();
        // The model of the running application leaves out the check constraints.
        return [.. db.GetService<IDesignTimeModel>().Model.GetEntityTypes()];
    }

    private async Task saveAsync(params object[] rows)
    {
        await using var db = _database.Open();
        db.AddRange(rows);
        await db.SaveChangesAsync();
    }

    private static T with<T>(T row, Action<T> change)
    {
        change(row);
        return row;
    }
}
