using System.Net;
using System.Net.Http.Headers;
using System.Text;
using LetsShop.Common.Settings;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Baskets;

/// <summary>The cookie of a visitor: when it is set, for how long, and what others can do with it.</summary>
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class GuestKeyTests : IAsyncDisposable
{
    private readonly TestClock _clock = new(TestRows.Now);
    private readonly List<TestShop> _shops = [];

    public async ValueTask DisposeAsync()
    {
        foreach (var shop in _shops)
            await shop.DisposeAsync();
    }

    [TestCase("", "letsshop-basket", "")]
    [TestCase("http://shop.example.com", "letsshop-basket", "")]
    [TestCase("https://shop.example.com", "__Host-letsshop-basket", " secure;")]
    [TestCase("HTTPS://shop.example.com/shop", "__Host-letsshop-basket", " secure;")]
    public async Task Only_the_browser_and_only_this_shop_get_the_key(string publicUrl, string name, string secure)
    {
        var (shop, server) = start(("HttpSettings:PublicUrl", publicUrl));
        var browser = new TestBrowser(server) { CookieName = name };
        await browser.AddAsync(await addProductAsync(shop));
        // 43 characters: 32 random bytes.
        Assert.That(browser.LastSetCookie, Does.Match($"^{name}=[A-Za-z0-9_-]{{43}}; max-age=2592000; path=/;{secure} samesite=lax; httponly$"));
        browser.SignIn(Guid.NewGuid());
        await browser.GetAsync();
        // A browser refuses one with __Host- that has other rules, and would keep the key.
        Assert.That(browser.LastSetCookie, Is.EqualTo($"{name}=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/;{secure} samesite=lax; httponly"));
    }

    [Test]
    public async Task With_HTTPS_the_other_name_counts_for_nothing()
    {
        var (shop, server) = start(("HttpSettings:PublicUrl", "https://shop.example.com"));
        var browser = new TestBrowser(server) { CookieName = "__Host-letsshop-basket" };
        await browser.AddAsync(await addProductAsync(shop));
        // A neighbor such as other.example.com can set this one.
        Assert.That((await new TestBrowser(server) { Key = browser.Key }.GetAsync()).Items, Is.Empty);
    }

    [Test]
    public async Task Only_a_product_makes_a_basket()
    {
        var (shop, server) = start();
        var (visitor, soldOut) = (new TestBrowser(server), await addProductAsync(shop, stock: 0));
        await visitor.GetAsync();
        await visitor.ClearAsync();
        await visitor.RemoveAsync(soldOut);
        await visitor.SetAsync(soldOut, 0);
        Assert.That(await visitor.TryAddAsync(soldOut), Is.EqualTo("409 NotEnoughStock"));
        Assert.That(await visitor.TryAddAsync(Guid.NewGuid()), Is.EqualTo("404 ProductNotFound"));
        Assert.That(visitor.Key, Is.Null);
        await TestBrowser.SignedIn(server, Guid.NewGuid()).GetAsync();
        await using var db = shop.Database.Open();
        Assert.That(await db.Baskets.AnyAsync(), Is.False);
    }

    [Test]
    public async Task Every_visitor_gets_another_key_and_the_database_has_none_of_them()
    {
        var (shop, server) = start();
        var product = await addProductAsync(shop);
        var keys = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            var visitor = new TestBrowser(server) { Key = "chosen-by-somebody" };
            await visitor.AddAsync(product);
            keys.Add(visitor.Key!);
        }
        Assert.That(keys, Is.Unique.And.None.EqualTo("chosen-by-somebody"));
        await using var db = shop.Database.Open();
        var hashes = await db.Baskets.Select(b => b.GuestKeyHash).ToArrayAsync();
        Assert.That(hashes, Has.Length.EqualTo(5).And.All.Match("^[0-9a-f]{64}$"));
        Assert.That(hashes.Intersect(keys), Is.Empty);
    }

    [Test]
    public async Task The_browser_keeps_the_key_as_long_as_the_basket_is_used()
    {
        var (shop, server) = start();
        var visitor = new TestBrowser(server);
        var product = await addProductAsync(shop);
        await visitor.AddAsync(product);
        var key = visitor.Key;
        _clock.Now += TimeSpan.FromMinutes(59);
        await visitor.GetAsync();
        Assert.That((visitor.LastSetCookie, await lastUseAsync()), Is.EqualTo(((string?)null, TestRows.Now)), "looking writes once an hour");
        _clock.Now += TimeSpan.FromMinutes(1);
        await visitor.GetAsync();
        Assert.That((visitor.LastSetCookie, await lastUseAsync()), Is.EqualTo(($"letsshop-basket={key}; max-age=2592000; path=/; samesite=lax; httponly", _clock.Now.UtcDateTime)));
        _clock.Now += TimeSpan.FromMinutes(1);
        await visitor.SetAsync(product, 2);
        Assert.That((visitor.LastSetCookie != null, visitor.Key, await lastUseAsync()), Is.EqualTo((true, key, _clock.Now.UtcDateTime)), "a change always");
        var customer = TestBrowser.SignedIn(server, Guid.NewGuid());
        await customer.AddAsync(product);
        _clock.Now += TimeSpan.FromHours(2);
        await customer.GetAsync();
        Assert.That(customer.LastSetCookie, Is.Null, "an account needs no key");

        async Task<DateTime> lastUseAsync()
        {
            await using var db = shop.Database.Open();
            return await db.Baskets.Where(b => b.GuestKeyHash != null).Select(b => b.LastUsedAt).SingleAsync();
        }
    }

    [Test]
    public async Task Another_site_cannot_change_the_basket()
    {
        var (shop, server) = start();
        var (visitor, product) = (new TestBrowser(server), await addProductAsync(shop));
        await visitor.AddAsync(product);
        // What a page of another site can send without asking first. SameSite keeps the cookie away from it; this is with the cookie.
        foreach (var type in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data; boundary=x", null })
        {
            var content = new ByteArrayContent(Encoding.UTF8.GetBytes($$"""{"productId":"{{product}}","quantity":5}"""));
            content.Headers.ContentType = type == null ? null : MediaTypeHeaderValue.Parse(type);
            using var refused = await visitor.SendAsync(new(HttpMethod.Post, "/api/basket/items") { Content = content });
            Assert.That(refused.StatusCode, Is.AnyOf(HttpStatusCode.UnsupportedMediaType, HttpStatusCode.BadRequest), type);
        }
        // Everything else needs the consent of the shop first.
        foreach (var method in new[] { "POST", "PUT", "DELETE" })
        {
            using var asked = await visitor.SendAsync(new(HttpMethod.Options, "/api/basket/items")
            {
                Headers = { { "Origin", "https://other.example.com" }, { "Access-Control-Request-Method", method }, { "Access-Control-Request-Headers", "content-type" } }
            });
            Assert.That(asked.Headers.Contains("Access-Control-Allow-Origin"), Is.False, method);
        }
        Assert.That((await visitor.GetAsync()).Items.Single().Quantity, Is.EqualTo(1));
    }

    [Test]
    public async Task No_proxy_keeps_a_basket()
    {
        using var answer = await new TestBrowser(start().Server).SendAsync(new(HttpMethod.Get, "/api/basket"));
        Assert.That(answer.Headers.CacheControl!.NoStore, Is.True);
    }

    private (TestShop Shop, TestApp Server) start(params (string, string)[] settings)
    {
        var shop = new TestShop(InternalDbType.Sqlite, settings) { AddServices = services => services.AddSingleton<TimeProvider>(_clock) };
        _shops.Add(shop);
        return (shop, shop.StartServer());
    }

    private static async Task<Guid> addProductAsync(TestShop shop, int stock = 10)
    {
        var product = TestRows.Product(stock);
        await using var db = shop.Database.Open();
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }
}
