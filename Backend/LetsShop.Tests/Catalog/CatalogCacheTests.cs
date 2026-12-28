using System.Collections.Concurrent;
using CommonLibraries;
using LetsShop.Database;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.Catalog.Services.Caching;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Harness.StandIns;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LetsShop.Tests.Catalog;

[Parallelizable(ParallelScope.All)]
public class CatalogCacheTests
{
    [Test]
    public async Task What_everybody_sees_comes_from_the_cache_for_a_minute()
    {
        var cache = new TestCache();
        await using var app = start(cache);
        var catalog = new TestCatalog(app);
        var product = await catalog.AddProductAsync(stock: 1);
        string[] paths = ["/api/products?count=5", $"/api/products/{product.Id}", "/api/brands", "/api/product-types"];
        var before = await readAsync(catalog.Visitor, paths);
        await changeBehindTheCacheAsync(app);
        Assert.That(await readAsync(catalog.Visitor, paths), Is.EqualTo(before));
        var kept = cache.Lifetimes.Where(l => l.Key != "catalog:generation").ToArray();
        Assert.That(kept, Has.Length.EqualTo(4));
        Assert.That(kept.Select(l => l.Value), Has.All.EqualTo(TimeSpan.FromSeconds(60)));

        // Others ask the database.
        Assert.That(await catalog.Visitor.GetStringAsync("/api/products?search=cha"), Does.Contain("Changed"));
        Assert.That(await catalog.Admin.GetStringAsync("/api/admin/products"), Does.Contain("Changed"));
        Assert.That(await catalog.Admin.GetStringAsync($"/api/admin/products/{product.Id}"), Does.Contain("Changed"));
        Assert.That(await catalog.Admin.GetStringAsync("/api/admin/brands"), Does.Contain("Changed"));
        // Each other question is another entry.
        foreach (var query in new[] { "count=6", "count=5&offset=0&orderByAsc=false", "count=5&orderBy=Price", $"count=5&brandId={product.Brand.Id}", $"count=5&typeId={product.Type.Id}" })
            Assert.That(await catalog.Visitor.GetStringAsync($"/api/products?{query}"), Does.Contain("Changed"), query);
    }

    [Test]
    public async Task Nobody_fills_the_cache_with_questions_that_find_nothing()
    {
        var cache = new TestCache();
        await using var app = start(cache);
        var catalog = new TestCatalog(app);
        await catalog.AddProductAsync();
        foreach (var path in new[] { $"/api/products/{Guid.NewGuid()}", $"/api/products?brandId={Guid.NewGuid()}", "/api/products?offset=1000", "/api/products?search=gloves" })
            await catalog.Visitor.GetAsync(path);
        Assert.That(cache.Keys, Is.EqualTo(new[] { "catalog:generation" }));
    }

    [Test]
    public async Task A_change_shows_at_once()
    {
        await using var app = start(new TestCache());
        var catalog = new TestCatalog(app);
        var product = await catalog.AddProductAsync(stock: 9);
        var path = $"/api/admin/products/{product.Id}";
        await changedAsync(() => catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, path, TestCatalog.InputOf(product, name: "New name")), "New name");
        await changedAsync(() => catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Post, $"{path}/stock", new { change = -9 }), "SoldOut");
        await changedAsync(() => catalog.Admin.CallAsync<CatalogNameDTO>(HttpMethod.Put, $"/api/admin/brands/{product.Brand.Id}", new { name = "New brand" }),
            "New brand");
        await changedAsync(() => catalog.Admin.CallAsync<CatalogNameDTO>(HttpMethod.Put, $"/api/admin/product-types/{product.Type.Id}", new { name = "New type" }),
            "New type");
        var picture = (await catalog.AddPictureAsync(product.Id, TestPictures.Png(4, 4))).PictureIds[0];
        await changedAsync(() => Task.CompletedTask, $"{picture}");
        var second = (await catalog.AddPictureAsync(product.Id, TestPictures.Png(4, 4))).PictureIds[1];
        await changedAsync(() => catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, $"{path}/pictures/order", new { pictureIds = new[] { second, picture } }),
            $"\"pictureId\":\"{second}\"");
        await changedAsync(() => catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Delete, $"/api/admin/pictures/{second}"), $"\"pictureId\":\"{picture}\"");
        await changedAsync(() => catalog.AddProductAsync("Another product"), "Another product");
        await catalog.Visitor.GetStringAsync("/api/brands");
        var brand = await catalog.AddBrandAsync("Only for a moment");
        Assert.That(await catalog.Visitor.GetStringAsync("/api/brands"), Does.Contain("Only for a moment"));
        await catalog.Admin.TryAsync(HttpMethod.Delete, $"/api/admin/brands/{brand.Id}");
        Assert.That(await catalog.Visitor.GetStringAsync("/api/brands"), Does.Not.Contain("Only for a moment"));

        // Reads first, so that the old list is in the cache.
        async Task changedAsync(Func<Task> change, string shown)
        {
            await catalog.Visitor.GetStringAsync("/api/products");
            await change();
            Assert.That(await catalog.Visitor.GetStringAsync("/api/products"), Does.Contain(shown));
        }
    }

    [Test]
    public async Task A_slow_old_read_does_not_come_back()
    {
        var cache = new TestCache();
        await using var app = start(cache);
        var catalog = new TestCatalog(app);
        var product = await catalog.AddProductAsync("Old name");
        var (arrived, mayGoOn) = (new TaskCompletionSource(), new TaskCompletionSource());
        cache.BeforeWrite = key =>
        {
            if (!key.Contains(":products:", StringComparison.Ordinal))
                return Task.CompletedTask;
            cache.BeforeWrite = _ => Task.CompletedTask;
            arrived.SetResult();
            return mayGoOn.Task;
        };
        var slow = catalog.Visitor.GetStringAsync("/api/products"); // has read the old name and is about to keep it
        await arrived.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, $"/api/admin/products/{product.Id}", TestCatalog.InputOf(product, name: "New name"));
        mayGoOn.SetResult();
        Assert.That(await slow, Does.Contain("Old name"));
        Assert.That(await catalog.Visitor.GetStringAsync("/api/products"), Does.Contain("New name"));
    }

    [Test]
    public async Task A_change_during_a_read_makes_the_value_old()
    {
        var cache = new CatalogCacheService(new TestCache(), TimeProvider.System, NullLogger<CatalogCacheService>.Instance);
        var first = await cache.GetAsync("a", async () =>
        {
            await cache.ClearAsync(); // the database has answered, and now somebody changes it
            return "old";
        }, CancellationToken.None);
        Assert.That(first, Is.EqualTo("old"));
        Assert.That(await cache.GetAsync("a", () => Task.FromResult("new"), CancellationToken.None), Is.EqualTo("new"));
        Assert.That(await cache.GetAsync("a", () => Task.FromResult("newer"), CancellationToken.None), Is.EqualTo("new"), "this one is kept");
    }

    [Test]
    public async Task Without_a_cache_the_shop_goes_on_and_says_so_once_a_minute()
    {
        var (cache, clock, log) = (new TestCache(), new TestClock(DateTimeOffset.UtcNow), new ConcurrentQueue<string>());
        await using var app = start(cache, services =>
            services.AddSingleton<TimeProvider>(clock).AddSingleton<ILoggerFactory>(new ListLoggerFactory(log)));
        var catalog = new TestCatalog(app);
        var product = await catalog.AddProductAsync();
        Assert.That(warnings(), Is.Zero);
        cache.IsBroken = true;
        cache.BeforeWrite = _ => Task.CompletedTask;
        var calls = cache.Calls;
        for (var i = 0; i < 33; i++)
        {
            var changed = await catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, $"/api/admin/products/{product.Id}",
                TestCatalog.InputOf(product, name: $"Name {i}"));
            Assert.That(changed.Name, Is.EqualTo($"Name {i}"));
            Assert.That((await catalog.Visitor.GetAsync<PaginationDTO<ProductListItemDTO>>("/api/products")).Items.Single().Name, Is.EqualTo($"Name {i}"));
            Assert.That((await catalog.Visitor.GetAsync<ProductDTO>($"/api/products/{product.Id}")).Name, Is.EqualTo($"Name {i}"));
        }
        Assert.That(await catalog.Visitor.GetAsync<CatalogNameDTO[]>("/api/brands"), Has.Length.EqualTo(1));
        Assert.That(warnings(), Is.EqualTo(1));
        Assert.That(cache.Calls - calls, Is.EqualTo(33), "each change tries it, and no page waits for a cache that failed a moment ago");

        clock.Now += TimeSpan.FromSeconds(61);
        await catalog.Visitor.GetStringAsync("/api/products");
        Assert.That(warnings(), Is.EqualTo(2));
        cache.IsBroken = false;
        clock.Now += TimeSpan.FromSeconds(11);
        await catalog.Visitor.GetStringAsync("/api/products");
        Assert.That(cache.Keys, Has.Some.Contains(":products:"), "it is used again");

        int warnings() => log.Count(m => m.StartsWith("The cache does not answer", StringComparison.Ordinal));
    }

    private static TestApp start(TestCache cache, Action<IServiceCollection>? add = null) => new()
    {
        AddServices = services =>
        {
            TestLogin.Add(services);
            services.AddSingleton<ICache>(cache);
            add?.Invoke(services);
        }
    };

    private static async Task<string[]> readAsync(HttpClient client, string[] paths) => await Task.WhenAll(paths.Select(client.GetStringAsync));

    private static async Task changeBehindTheCacheAsync(TestApp app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        await db.Products.ExecuteUpdateAsync(s => s.SetProperty(p => p.Name, "Changed").SetProperty(p => p.SearchName, "changed"));
        await db.Brands.ExecuteUpdateAsync(s => s.SetProperty(b => b.Name, "Changed"));
        await db.ProductTypes.ExecuteUpdateAsync(s => s.SetProperty(t => t.Name, "Changed"));
    }
}
