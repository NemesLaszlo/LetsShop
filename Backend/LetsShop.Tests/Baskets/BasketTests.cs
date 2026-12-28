using System.Security.Cryptography;
using System.Text;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Database;
using LetsShop.Services.Baskets.Models;
using LetsShop.Services.Baskets.Models.DTOs;
using LetsShop.Services.Baskets.Services;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Baskets;

/// <summary>What a basket takes, how it follows the products, and what several requests do to it at the same moment.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class BasketTests
{
    private readonly TestClock _clock = new(TestRows.Now);
    private readonly TestShop _shop;
    private TestApp _one = null!;
    private TestApp _two = null!;

    public BasketTests(DbType type) => _shop = new(type) { AddServices = services => services.AddSingleton<TimeProvider>(_clock) };

    [OneTimeSetUp]
    public void Start() => (_one, _two) = (_shop.StartServer(), _shop.StartServer());

    [OneTimeTearDown]
    public ValueTask Stop() => _shop.DisposeAsync();

    [Test]
    public async Task It_shows_the_products_as_they_are_now()
    {
        var (gloves, hat, scarf) = (await addProductAsync(), await addProductAsync(), await addProductAsync());
        var visitor = new TestBrowser(_one);
        await visitor.AddAsync(gloves, 2);
        await visitor.AddAsync(hat, 3);
        var filled = await visitor.AddAsync(scarf);
        Assert.That(linesOf(filled), Is.EqualTo(new[] { (gloves, 2), (hat, 3), (scarf, 1) }), "as they were put in");
        Assert.That(filled.Items.Select(i => (i.Name, i.UnitPrice, i.LineTotal, i.Available, i.Problem, i.PictureId)).First(),
            Is.EqualTo(("Warm Gloves", 1099L, 2198L, 10, (BasketProblem?)null, (Guid?)null)));
        Assert.That(filled.Subtotal, Is.EqualTo(6 * 1099));

        var (second, first) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await using (var db = _shop.Database.Open())
        {
            await db.Products.Where(p => p.Id == gloves).ExecuteUpdateAsync(s => s.SetProperty(p => p.Name, "Warmer Gloves").SetProperty(p => p.Price, 2000));
            await db.Products.Where(p => p.Id == hat).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, 2));
            await db.Products.Where(p => p.Id == scarf).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, false));
            db.ProductPictures.AddRange(pictureOf(gloves, second, 2), pictureOf(gloves, first, 1));
            await db.SaveChangesAsync();
        }
        var later = await visitor.GetAsync();
        Assert.That(later.Items.Select(i => (i.Name, i.LineTotal, i.Quantity, i.Available, i.Problem, i.PictureId)), Is.EqualTo(new[]
        {
            ("Warmer Gloves", 4000L, 2, 10, (BasketProblem?)null, (Guid?)first),
            ("Warm Gloves", 3297L, 3, 2, BasketProblem.LessInStock, null),
            ("Warm Gloves", 1099L, 1, 10, BasketProblem.Unavailable, null)
        }));
        Assert.That(later.Subtotal, Is.EqualTo(4000 + 3297 + 1099));

        // Each problem has a way out, also when the product is not sold any more.
        Assert.That(await visitor.TrySetAsync(scarf, 1), Is.EqualTo("404 ProductNotFound"));
        await visitor.SetAsync(scarf, 0);
        Assert.That((await visitor.SetAsync(hat, 2)).Items.Select(i => i.Problem), Is.All.Null.And.Exactly(2).Items);
    }

    [Test]
    public async Task What_is_put_in_has_limits()
    {
        var (few, many, off) = (await addProductAsync(stock: 4), await addProductAsync(stock: 500), await addProductAsync(isActive: false));
        var visitor = new TestBrowser(_one);
        await visitor.AddAsync(few, 3);
        Assert.That(await visitor.TryAddAsync(few, 2), Is.EqualTo("409 NotEnoughStock"));
        Assert.That(await visitor.TrySetAsync(few, 5), Is.EqualTo("409 NotEnoughStock"));
        await visitor.AddAsync(many, 60);
        Assert.That(linesOf(await visitor.AddAsync(many, 60)), Is.EqualTo(new[] { (few, 3), (many, 99) }));
        Assert.That(await visitor.TryAddAsync(off), Is.EqualTo("404 ProductNotFound"));
        Assert.That(await visitor.TryAddAsync(Guid.NewGuid()), Is.EqualTo("404 ProductNotFound"));
        Assert.That(linesOf(await visitor.SetAsync(few, 4)), Is.EqualTo(new[] { (few, 4), (many, 99) }));
        Assert.That(linesOf(await visitor.RemoveAsync(few)), Is.EqualTo(new[] { (many, 99) }));
        Assert.That(linesOf(await visitor.SetAsync(few, 1)), Is.EqualTo(new[] { (many, 99), (few, 1) }), "another tab had removed it");
        Assert.That((await visitor.ClearAsync()).Items, Is.Empty);
        Assert.That((await visitor.GetAsync()).Subtotal, Is.Zero);
    }

    [Test]
    public async Task Everybody_sees_only_the_own_basket()
    {
        var product = await addProductAsync();
        var (ada, ben) = (TestBrowser.SignedIn(_one, Guid.NewGuid()), new TestBrowser(_one));
        await ada.AddAsync(product, 2);
        await ben.AddAsync(product, 3);

        foreach (var key in new[] { null, "", "null", "guessed", $"{ben.Key}x", ben.Key!.ToUpperInvariant() })
            Assert.That((await new TestBrowser(_two) { Key = key }.GetAsync()).Items, Is.Empty, $"with the key {key ?? "(none)"}");
        await using (var db = _shop.Database.Open())
            foreach (var hash in await db.Baskets.Where(b => b.GuestKeyHash != null).Select(b => b.GuestKeyHash!).ToArrayAsync())
                Assert.That((await new TestBrowser(_two) { Key = hash }.GetAsync()).Items, Is.Empty, "what the table has opens nothing");
        foreach (var stranger in new[] { new TestBrowser(_two), TestBrowser.SignedIn(_two, Guid.NewGuid()) })
        {
            await stranger.ClearAsync();
            await stranger.RemoveAsync(product);
            await stranger.SetAsync(product, 1);
        }
        Assert.That(linesOf(await ada.GetAsync()), Is.EqualTo(new[] { (product, 2) }));
        Assert.That(linesOf(await ben.GetAsync()), Is.EqualTo(new[] { (product, 3) }));
        Assert.That(linesOf(await new TestBrowser(_two) { Key = ben.Key }.GetAsync()), Is.EqualTo(new[] { (product, 3) }), "on every server");
    }

    [Test]
    public async Task Two_tabs_that_add_the_same_product_at_once_add_both()
    {
        var (hat, gloves) = (await addProductAsync(), await addProductAsync(stock: 10));
        var tab = new TestBrowser(_one);
        await tab.AddAsync(hat);
        var other = new TestBrowser(_two) { Key = tab.Key };
        await atOnceAsync(await basketOfAsync(tab.Key!), () => tab.AddAsync(gloves, 2), () => other.AddAsync(gloves, 3));
        Assert.That(linesOf(await tab.GetAsync()), Is.EqualTo(new[] { (hat, 1), (gloves, 5) }), "a new line");
        await atOnceAsync(await basketOfAsync(tab.Key!), () => tab.AddAsync(gloves), () => other.AddAsync(gloves));
        Assert.That(linesOf(await tab.GetAsync()), Is.EqualTo(new[] { (hat, 1), (gloves, 7) }), "a line that was there");
        var outcomes = await atOnceAsync(await basketOfAsync(tab.Key!), () => tab.TryAddAsync(gloves, 2), () => other.TryAddAsync(gloves, 2));
        Assert.That(outcomes, Is.EquivalentTo(new[] { "200", "409 NotEnoughStock" }));
    }

    [Test]
    public async Task Two_tabs_cannot_both_add_the_last_product_that_fits()
    {
        var products = await addProductsAsync(Basket.MaxProducts + 1);
        var account = Guid.NewGuid();
        await fillAsync(TestRows.Basket(accountId: account), products[..^2]);
        var (tab, other) = (TestBrowser.SignedIn(_one, account), TestBrowser.SignedIn(_two, account));
        var outcomes = await atOnceAsync(await basketOfAsync(account), () => tab.TryAddAsync(products[^2]), () => other.TryAddAsync(products[^1]));
        Assert.That(outcomes, Is.EquivalentTo(new[] { "200", "409 BasketFull" }));
        Assert.That(linesOf(await tab.AddAsync(products[0])), Does.Contain((products[0], 2)), "more of what is there always fits");
    }

    [Test]
    public async Task Two_first_products_of_an_account_at_once_are_in_one_basket()
    {
        var (gloves, hat, account) = (await addProductAsync(), await addProductAsync(), Guid.NewGuid());
        await using (var db = _shop.Database.Open())
        await using (var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted))
        {
            // Both requests find no basket and make one, and wait for this row that is never committed.
            db.Baskets.Add(TestRows.Basket(accountId: account));
            await db.SaveChangesAsync();
            var added = new[] { TestBrowser.SignedIn(_one, account).AddAsync(gloves), TestBrowser.SignedIn(_two, account).AddAsync(hat) };
            await Task.Delay(TimeSpan.FromSeconds(1));
            await transaction.RollbackAsync();
            await Task.WhenAll(added);
        }
        Assert.That(linesOf(await TestBrowser.SignedIn(_one, account).GetAsync()), Is.EquivalentTo(new[] { (gloves, 1), (hat, 1) }));
    }

    [Test]
    public async Task The_basket_from_before_the_login_is_added_to_that_of_the_account()
    {
        var (gloves, hat, scarf, account) = (await addProductAsync(stock: 500), await addProductAsync(), await addProductAsync(), Guid.NewGuid());
        await TestBrowser.SignedIn(_one, account).AddAsync(gloves, 60);
        var browser = new TestBrowser(_one);
        await browser.AddAsync(hat, 2);
        await browser.AddAsync(gloves, 60);
        await browser.AddAsync(scarf, 4);
        // Sold out and switched off meanwhile: that is for the customer to see, so nothing gets lost at the login.
        await using (var db = _shop.Database.Open())
        {
            await db.Products.Where(p => p.Id == hat).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, 0));
            await db.Products.Where(p => p.Id == scarf).ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, false));
        }
        var key = browser.Key;
        browser.SignIn(account);
        var merged = await browser.GetAsync();
        Assert.That(merged.Items.Select(i => (i.ProductId, i.Quantity, i.Problem)), Is.EqualTo(new[]
        {
            (gloves, 99, (BasketProblem?)null), (hat, 2, BasketProblem.LessInStock), (scarf, 4, BasketProblem.Unavailable)
        }));
        Assert.That(browser.Key, Is.Null, "the browser has no key any more");

        await browser.SetAsync(gloves, 1);
        browser.Key = key;
        Assert.That(linesOf(await browser.GetAsync()).First(), Is.EqualTo((gloves, 1)), "the same request once more");
        Assert.That(browser.Key, Is.Null);
        var signedOut = new TestBrowser(_two) { Key = key };
        Assert.That((await signedOut.GetAsync()).Items, Is.Empty, "the key opens nothing any more");
        await signedOut.AddAsync(gloves);
        Assert.That(signedOut.Key, Is.Not.EqualTo(key), "and is never used again");
    }

    [Test]
    public async Task Every_request_after_the_login_adds_the_old_basket()
    {
        var (gloves, hat) = (await addProductAsync(), await addProductAsync());
        foreach (var request in new Func<TestBrowser, Task<BasketDTO>>[] { b => b.GetAsync(), b => b.AddAsync(hat), b => b.SetAsync(hat, 1) })
        {
            var browser = new TestBrowser(_one);
            await browser.AddAsync(gloves, 2);
            browser.SignIn(Guid.NewGuid());
            Assert.That(linesOf(await request(browser)).First(), Is.EqualTo((gloves, 2)));
            Assert.That(browser.Key, Is.Null);
        }
        var clearing = new TestBrowser(_one);
        await clearing.AddAsync(gloves);
        clearing.SignIn(Guid.NewGuid());
        await clearing.ClearAsync();
        Assert.That((await clearing.GetAsync()).Items, Is.Empty, "it does not come back");
    }

    [Test]
    public async Task Requests_on_two_servers_at_once_add_the_old_basket_once()
    {
        var (gloves, hat, account) = (await addProductAsync(), await addProductAsync(), Guid.NewGuid());
        await TestBrowser.SignedIn(_one, account).AddAsync(gloves);
        var visitor = new TestBrowser(_one);
        await visitor.AddAsync(gloves, 2);
        await visitor.AddAsync(hat, 3);
        var answers = await atOnceAsync(await basketOfAsync(visitor.Key!), () => TestBrowser.SignedIn(_one, account, visitor.Key).GetAsync(),
            () => TestBrowser.SignedIn(_two, account, visitor.Key).GetAsync(), () => TestBrowser.SignedIn(_two, account, visitor.Key).GetAsync());
        foreach (var answer in answers)
            Assert.That(linesOf(answer), Is.EqualTo(new[] { (gloves, 3), (hat, 3) }));
    }

    [Test]
    public async Task Baskets_of_two_browsers_come_together_at_once()
    {
        var (gloves, hat, account) = (await addProductAsync(), await addProductAsync(), Guid.NewGuid());
        var (phone, laptop) = (new TestBrowser(_one), new TestBrowser(_two));
        await phone.AddAsync(gloves, 2);
        await laptop.AddAsync(gloves, 3);
        await laptop.AddAsync(hat);
        await TestBrowser.SignedIn(_one, account).AddAsync(hat);
        phone.SignIn(account);
        laptop.SignIn(account);
        await atOnceAsync(await basketOfAsync(account), phone.GetAsync, laptop.GetAsync);
        Assert.That(linesOf(await phone.GetAsync()), Is.EqualTo(new[] { (gloves, 5), (hat, 2) }));
    }

    [Test]
    public async Task A_product_that_is_added_during_the_login_is_not_lost()
    {
        var (gloves, hat, account) = (await addProductAsync(), await addProductAsync(), Guid.NewGuid());
        var tab = new TestBrowser(_one);
        await tab.AddAsync(gloves);
        var signedIn = TestBrowser.SignedIn(_two, account, tab.Key);
        await atOnceAsync(await basketOfAsync(tab.Key!), signedIn.GetAsync, () => tab.AddAsync(hat));
        // Either the product came first and moved with the others, or the visitor has a new basket now.
        tab.SignIn(account);
        Assert.That(linesOf(await tab.GetAsync()), Is.EquivalentTo(new[] { (gloves, 1), (hat, 1) }));
    }

    [Test]
    public async Task A_request_whose_basket_is_deleted_at_this_moment_makes_a_new_one()
    {
        var (gloves, hat, account) = (await addProductAsync(), await addProductAsync(), Guid.NewGuid());
        var (visitor, customer) = (new TestBrowser(_one), TestBrowser.SignedIn(_one, account));
        await visitor.AddAsync(gloves);
        await customer.AddAsync(gloves);
        var key = visitor.Key;
        await whileHeldAsync(await basketOfAsync(key!), true, () => visitor.AddAsync(hat));
        Assert.That(linesOf(await visitor.GetAsync()), Is.EqualTo(new[] { (hat, 1) }));
        Assert.That(visitor.Key, Is.Not.EqualTo(key));
        await whileHeldAsync(await basketOfAsync(account), true, () => customer.AddAsync(hat));
        Assert.That(linesOf(await customer.GetAsync()), Is.EqualTo(new[] { (hat, 1) }));
        visitor.SignIn(account);
        await whileHeldAsync(await basketOfAsync(account), true, visitor.GetAsync);
        Assert.That(linesOf(await visitor.GetAsync()), Is.EqualTo(new[] { (hat, 1) }), "what the visitor had is not lost with the old one");
    }

    [Test]
    public async Task A_server_that_dies_while_it_adds_the_old_basket_changes_nothing()
    {
        var (gloves, hat, account) = (await addProductAsync(), await addProductAsync(), Guid.NewGuid());
        await TestBrowser.SignedIn(_one, account).AddAsync(gloves);
        var visitor = new TestBrowser(_one);
        await visitor.AddAsync(gloves, 2);
        await visitor.AddAsync(hat, 3);
        _shop.CrashPoints.DieAt(BasketMergeService.ItemsMoved);
        _ = TestBrowser.SignedIn(_one, account, visitor.Key).GetAsync().ContinueWith(dead => dead.Exception, TaskScheduler.Default);
        await _shop.CrashPoints.Reached.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.That(linesOf(await visitor.GetAsync()), Is.EqualTo(new[] { (gloves, 2), (hat, 3) }));
        Assert.That(linesOf(await TestBrowser.SignedIn(_two, account, visitor.Key).GetAsync()), Is.EqualTo(new[] { (gloves, 3), (hat, 3) }));
    }

    [Test]
    public async Task A_full_basket_takes_what_was_put_in_first()
    {
        var products = await addProductsAsync(Basket.MaxProducts + 2);
        var (account, visitor) = (Guid.NewGuid(), new TestBrowser(_one));
        await fillAsync(TestRows.Basket(accountId: account), products[..(Basket.MaxProducts - 1)]);
        await visitor.AddAsync(products[^3]);
        await visitor.AddAsync(products[^2]);
        await visitor.AddAsync(products[0], 4);
        visitor.SignIn(account);
        var merged = linesOf(await visitor.GetAsync());
        Assert.That(merged, Has.Length.EqualTo(Basket.MaxProducts));
        Assert.That(merged, Does.Contain((products[^3], 1)).And.Contain((products[0], 5)), "what is there already needs no room");
    }

    [Test]
    public async Task A_basket_is_deleted_30_days_after_its_last_use()
    {
        var (product, start) = (await addProductAsync(), _clock.Now);
        try
        {
            var (looked, forgotten, account) = (new TestBrowser(_one), new TestBrowser(_one), TestBrowser.SignedIn(_one, Guid.NewGuid()));
            foreach (var browser in new[] { looked, forgotten, account })
                await browser.AddAsync(product);
            var forgottenId = await basketOfAsync(forgotten.Key!);
            _clock.Now = start.AddDays(20);
            await looked.GetAsync();
            _clock.Now = start.AddDays(30);
            await cleanUpAsync();
            Assert.That((await forgotten.GetAsync()).Items, Is.Not.Empty, "the last day counts, and this is a use again");
            _clock.Now = start.AddDays(31);
            await cleanUpAsync();
            Assert.That((await account.GetAsync()).Items, Is.Empty);
            Assert.That((await looked.GetAsync()).Items, Is.Not.Empty, "looking is a use");
            _clock.Now = start.AddDays(61);
            await cleanUpAsync();
            Assert.That((await forgotten.GetAsync()).Items, Is.Empty);
            Assert.That((await looked.GetAsync()).Items, Is.Not.Empty);
            await using var db = _shop.Database.Open();
            Assert.That(await db.BasketItems.AnyAsync(i => i.BasketId == forgottenId), Is.False);
            Assert.That(await db.Products.AnyAsync(p => p.Id == product), Is.True);
            Assert.That(linesOf(await account.AddAsync(product)), Is.EqualTo(new[] { (product, 1) }), "and the account starts again");
        }
        finally
        {
            _clock.Now = start;
        }
    }

    private static (Guid ProductId, int Quantity)[] linesOf(BasketDTO basket) => [.. basket.Items.Select(i => (i.ProductId, i.Quantity))];

    private static ProductPicture pictureOf(Guid productId, Guid id, int position) =>
        new() { Id = id, ProductId = productId, Position = position, FileKey = $"pictures/{id:N}", Width = 1, Height = 1 };

    /// <summary>
    /// Sends requests at the same moment: the test holds the basket until all of them wait for it. So they have all read what they read
    /// before that, and only the lock of the basket decides.
    /// </summary>
    private Task<T[]> atOnceAsync<T>(Guid basketId, params Func<Task<T>>[] requests) => whileHeldAsync(basketId, false, requests);

    /// <param name="basketId">The basket for which the requests wait.</param>
    /// <param name="delete">Whether it is gone when they go on.</param>
    /// <param name="requests">What waits.</param>
    private async Task<T[]> whileHeldAsync<T>(Guid basketId, bool delete, params Func<Task<T>>[] requests)
    {
        await using var db = _shop.Database.Open();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        await db.UseAsync(basketId, TestRows.Now, default);
        var running = requests.Select(request => request()).ToArray();
        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.That(running.Any(r => r.IsCompleted), Is.False, "nobody waited for the basket");
        if (delete)
        {
            await db.Baskets.Where(b => b.Id == basketId).ExecuteDeleteAsync();
            await transaction.CommitAsync();
        }
        else
            await transaction.RollbackAsync();
        return await Task.WhenAll(running);
    }

    private async Task<Guid> basketOfAsync(string key)
    {
        await using var db = _shop.Database.Open();
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        return await db.Baskets.Where(b => b.GuestKeyHash == hash).Select(b => b.Id).SingleAsync();
    }

    private async Task<Guid> basketOfAsync(Guid accountId)
    {
        await using var db = _shop.Database.Open();
        return await db.Baskets.Where(b => b.AccountId == accountId).Select(b => b.Id).SingleAsync();
    }

    private async Task<Guid> addProductAsync(int stock = 10, bool isActive = true)
    {
        var product = TestRows.Product(stock);
        product.IsActive = isActive;
        await using var db = _shop.Database.Open();
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product.Id;
    }

    private async Task<Guid[]> addProductsAsync(int count)
    {
        var products = Enumerable.Range(0, count).Select(_ => TestRows.Product()).ToArray();
        await using var db = _shop.Database.Open();
        db.Products.AddRange(products);
        await db.SaveChangesAsync();
        return [.. products.Select(p => p.Id)];
    }

    /// <summary>One of each. In the database, because the API has a limit for one address.</summary>
    private async Task fillAsync(Basket basket, IEnumerable<Guid> products)
    {
        basket.Items.AddRange(products.Select(id => new BasketItem { BasketId = basket.Id, ProductId = id, Quantity = 1 }));
        await using var db = _shop.Database.Open();
        db.Baskets.Add(basket);
        await db.SaveChangesAsync();
    }

    // On both servers at once, as it can happen.
    private Task cleanUpAsync() => Task.WhenAll(new[] { _one, _two }.Select(async server =>
    {
        await using var scope = server.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetServices<ICleanUpService>().Single(s => s.Name == "baskets").CleanUpAsync(default);
    }));
}
