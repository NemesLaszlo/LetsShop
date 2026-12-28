using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Orders;
using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;

namespace LetsShop.Tests.Orders;

/// <summary>What somebody has to look at, and the notes that clear it.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class OrderAttentionTests(InternalDbType type)
{
    private const string First = "The amount is wrong.";
    private const string Second = "A refund failed.";
    private static readonly Guid admin = Guid.NewGuid();
    private OrderShop _shop = null!;

    [OneTimeSetUp]
    public void Start() => _shop = new(type);

    [OneTimeTearDown]
    public ValueTask Stop() => _shop?.DisposeAsync() ?? default; // null when this engine is left out

    [SetUp]
    public void Reset() => _shop.Clock.Now = TestRows.Now;

    [Test]
    public async Task The_same_text_is_one_entry_and_one_mail_until_somebody_has_cleared_it()
    {
        var order = await addAsync();
        await setAsync(order, First);
        await setAsync(order, First);
        await setOnceAsync(order, First);
        Assert.That(_shop.MailsOf(order), Is.EqualTo(new[] { $"seller: {order.Number} {First}" }));

        await clearAsync(order, (await seeAsync(order)).OpenAttention.Single().Id);
        await setOnceAsync(order, First);
        Assert.That((await seeAsync(order)).OpenAttention, Is.Empty, "once for an order");
        await setAsync(order, First);
        Assert.That((await seeAsync(order)).OpenAttention.Select(a => a.Text), Is.EqualTo(new[] { First }));
        Assert.That(_shop.MailsOf(order), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task Two_servers_that_see_the_same_problem_write_it_once()
    {
        var order = await addAsync();
        await _shop.WhileAsync(db => OrderShop.TouchAsync(db, order.Id), set(_shop.One), set(_shop.Two), set(_shop.One), set(_shop.Two));
        Assert.That((await _shop.OrderAsync(order.Id)).History, Has.Count.EqualTo(1));
        Assert.That(_shop.MailsOf(order), Has.Length.EqualTo(1));

        Func<Task<bool>> set(TestApp server) => async () =>
        {
            await OrderShop.UseAsync<IOrderAttentionService>(server, s => s.SetAsync(order.Id, First, default));
            return true;
        };
    }

    [Test]
    public async Task A_note_clears_what_the_page_showed_and_nothing_newer()
    {
        var order = await addAsync();
        await setAsync(order, First);
        var shown = (await seeAsync(order)).OpenAttention.Single().Id;
        _shop.Clock.Now = TestRows.Now.AddMinutes(-5); // another server, whose clock is behind
        await setAsync(order, Second);
        await setAsync(order, First);

        var both = await seeAsync(order);
        Assert.That(both.OpenAttention.Select(a => a.Text), Is.EqualTo(new[] { Second, First }), "newest first");
        Assert.That((await _shop.OrderAsync(order.Id)).Attention, Is.EqualTo(Second));

        var left = await clearAsync(order, shown);
        Assert.That(left.OpenAttention.Select(a => a.Text), Is.EqualTo(new[] { Second }));
        Assert.That((await _shop.OrderAsync(order.Id)).Attention, Is.EqualTo(Second));

        await setAsync(order, First);
        Assert.That((await _shop.OrderAsync(order.Id)).Attention, Is.EqualTo(First));
        var none = await clearAsync(order, (await seeAsync(order)).OpenAttention[0].Id);
        Assert.That((none.OpenAttention.Count, (await _shop.OrderAsync(order.Id)).Attention), Is.EqualTo((0, (string?)null)));
        Assert.That(_shop.AuditOf(order).Select(e => e.Kind), Is.EqualTo(new[] { AuditKind.AttentionCleared, AuditKind.AttentionCleared }));
    }

    [Test]
    public async Task A_note_that_comes_too_late_clears_nothing()
    {
        var order = await addAsync();
        await setAsync(order, First);
        await setAsync(order, Second);
        var texts = (await seeAsync(order)).OpenAttention;
        _shop.Clock.Now = TestRows.Now.AddMinutes(1);
        await clearAsync(order, texts[0].Id);
        _shop.Clock.Now = TestRows.Now.AddMinutes(2);
        var again = await clearAsync(order, texts[1].Id);
        Assert.That(again.History.Select(e => e.Type), Is.EqualTo(new[]
        {
            OrderEventType.AttentionSet, OrderEventType.AttentionSet, OrderEventType.AttentionCleared, OrderEventType.Note
        }), "the second note clears nothing, so it is only a note");
        Assert.That(_shop.AuditOf(order), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task A_note_can_only_clear_a_text_of_its_order()
    {
        var (order, other) = (await addAsync(), await addAsync());
        await setAsync(other, First);
        var foreign = (await seeAsync(other)).OpenAttention.Single().Id;
        Assert.That(await noteAsync(foreign), Is.EqualTo("400 InvalidInput"));
        Assert.That(await noteAsync(Guid.NewGuid()), Is.EqualTo("400 InvalidInput"));
        Assert.That((await _shop.OrderAsync(order.Id)).History, Is.Empty);
        Assert.That((await seeAsync(other)).OpenAttention, Has.Count.EqualTo(1));

        Task<string> noteAsync(Guid upTo) => OrderShop.AdministratorOn(_shop.One, admin)
            .TryAsync(HttpMethod.Post, $"/api/admin/orders/{order.Id}/notes", new { text = "Done", clearAttentionUpTo = upTo });
    }

    [Test]
    public async Task A_text_for_an_order_that_is_gone_is_ignored()
    {
        await OrderShop.UseAsync<IOrderAttentionService>(_shop.One, s => s.SetAsync(Guid.NewGuid(), First, default));
        Assert.That(_shop.Mails.Mails, Has.None.EqualTo($"seller: 0 {First}"));
    }

    [Test]
    public async Task Notes_have_an_author_and_refuse_what_is_no_text()
    {
        var order = await addAsync();
        _shop.Names.Names[admin] = "Grace Example";
        var client = OrderShop.AdministratorOn(_shop.One, admin);
        var path = $"/api/admin/orders/{order.Id}/notes";
        foreach (var text in new[] { "", "  ", "a\0b", new string('x', OrderEvent.NoteLength + 1) })
            Assert.That(await client.TryAsync(HttpMethod.Post, path, new { text }), Is.EqualTo("400 InvalidInput"), text);
        var seen = await client.CallAsync<AdminOrderDTO>(HttpMethod.Post, path, new { text = " Called the buyer. " });
        Assert.That(seen.History.Select(e => (e.Type, e.Note, e.Administrator)), Is.EqualTo(new[] { (OrderEventType.Note, "Called the buyer.", "Grace Example") }));
        _shop.Names.Names.TryRemove(admin, out _);
        Assert.That((await seeAsync(order)).History.Single().Administrator, Is.Null, "the account was deleted");
    }

    [Test]
    public async Task Customers_never_see_what_administrators_write()
    {
        var order = await addAsync();
        await setAsync(order, "secret: the bank asks");
        await clearAsync(order, (await seeAsync(order)).OpenAttention.Single().Id);
        await setAsync(order, "secret: a refund failed");
        var client = new TestBuyer(_shop, order.AccountId!.Value).Client;
        foreach (var path in new[] { "/api/orders", $"/api/orders/{order.Id}" })
        {
            var json = await client.GetStringAsync(new Uri(path, UriKind.Relative));
            Assert.That(json, Does.Contain($"{order.Number}").And.Not.Contain("secret").IgnoreCase.And.Not.Contain("attention").IgnoreCase
                .And.Not.Contain("history").IgnoreCase, path);
        }
        Assert.That(await client.TryAsync(HttpMethod.Get, $"/api/admin/orders/{order.Id}"), Is.EqualTo("403 Forbidden"));
    }

    private async Task<Order> addAsync() => await _shop.AddOrderAsync(TestRows.Order(await _shop.AddProductAsync(), Guid.NewGuid()));

    private Task setAsync(Order order, string text) => OrderShop.UseAsync<IOrderAttentionService>(_shop.One, s => s.SetAsync(order.Id, text, default));

    private Task setOnceAsync(Order order, string text) => OrderShop.UseAsync<IOrderAttentionService>(_shop.Two, s => s.SetOnceAsync(order.Id, text, default));

    private Task<AdminOrderDTO> seeAsync(Order order) => OrderShop.AdministratorOn(_shop.One, admin).GetAsync<AdminOrderDTO>($"/api/admin/orders/{order.Id}");

    private Task<AdminOrderDTO> clearAsync(Order order, Guid upTo) => OrderShop.AdministratorOn(_shop.Two, admin)
        .CallAsync<AdminOrderDTO>(HttpMethod.Post, $"/api/admin/orders/{order.Id}/notes", new { text = "secret: looked at it", clearAttentionUpTo = upTo });
}
