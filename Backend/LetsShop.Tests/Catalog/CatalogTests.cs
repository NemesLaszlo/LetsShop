using CommonLibraries;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.Catalog.Services.Pictures;
using LetsShop.Tests.Harness;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Catalog;

/// <summary>What the database decides: finding, ordering, and what two requests do at the same moment.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class CatalogTests(InternalDbType type)
{
    // In the order in which the shop shows them. Spaces, hyphens, apostrophes and accents are where the engines differ by themselves.
    private static readonly string[] names =
    [
        "100% Wool", "Apple 10", "apple 2", "Apple Pie", "apple-pie", "ApplePie", "Back\\Slash", "eclair", "O'Neill", "oneill", "Size [a-z]",
        "under_score", "Underscore", "zebra", "Äpfel", "Éclair"
    ];

    private readonly TestShop _shop = new(type);
    private TestCatalog _one = null!;
    private TestCatalog _two = null!;

    [OneTimeSetUp]
    public void Start() => (_one, _two) = (new(_shop.StartServer()), new(_shop.StartServer()));

    [OneTimeTearDown]
    public ValueTask Stop() => _shop.DisposeAsync();

    [Test]
    public async Task The_order_is_the_same_on_every_engine()
    {
        var brand = (await _one.AddBrandAsync()).Id;
        var typeId = (await _one.AddTypeAsync()).Id;
        // Mixed, so that no engine returns the right order by chance. Always two have the same price.
        foreach (var (index, name) in names.Index().OrderBy(n => n.Index * 7 % names.Length))
            await _one.AddProductAsync(name, 1000 + index / 2 % 3, brandId: brand, typeId: typeId);

        Assert.That(await namesAsync($"brandId={brand}&count=48"), Is.EqualTo(names));
        Assert.That(await namesAsync($"brandId={brand}&count=48&orderByAsc=false"), Is.EqualTo(names.Reverse()));
        var byPrice = names.Index().OrderBy(n => n.Index / 2 % 3).ThenBy(n => n.Index).Select(n => n.Item);
        Assert.That(await namesAsync($"brandId={brand}&count=48&orderBy=Price"), Is.EqualTo(byPrice));
        var fromExpensive = names.Index().OrderByDescending(n => n.Index / 2 % 3).ThenBy(n => n.Index).Select(n => n.Item);
        Assert.That(await namesAsync($"brandId={brand}&count=48&orderBy=Price&orderByAsc=false"), Is.EqualTo(fromExpensive));

        foreach (var (search, found) in new (string, string[])[]
        {
            ("0%", ["100% Wool"]), ("r_", ["under_score"]), ("[a", ["Size [a-z]"]), ("k\\s", ["Back\\Slash"]), ("o'n", ["O'Neill"]),
            ("eclair", ["eclair"]), ("ÉCL", ["Éclair"]), ("APPLE", ["Apple 10", "apple 2", "Apple Pie", "apple-pie", "ApplePie"]), ("e p", ["Apple Pie"]),
            ("%%", []), ("__", []), ("'; DROP TABLE Products; --", [])
        })
            Assert.That(await namesAsync($"brandId={brand}&count=48&search={Uri.EscapeDataString(search)}"), Is.EqualTo(found), search);
    }

    [Test]
    public async Task Pages_have_every_product_once()
    {
        var brand = (await _one.AddBrandAsync()).Id;
        var typeId = (await _one.AddTypeAsync()).Id;
        for (var i = 0; i < 7; i++)
            await _one.AddProductAsync("The same", 500, brandId: brand, typeId: typeId);
        foreach (var order in new[] { "orderBy=Name", "orderBy=Name&orderByAsc=false", "orderBy=Price", "orderBy=Price&orderByAsc=false" })
        {
            var ids = new List<Guid>();
            for (var offset = 0; offset < 9; offset += 3)
            {
                var page = await _one.Visitor.GetAsync<PaginationDTO<ProductListItemDTO>>($"/api/products?brandId={brand}&{order}&count=3&offset={offset}");
                Assert.That((page.TotalItemCount, page.Offset, page.Count), Is.EqualTo((7, offset, 3)));
                ids.AddRange(page.Items.Select(p => p.Id));
            }
            Assert.That(ids, Has.Count.EqualTo(7).And.Unique, order);
        }
    }

    [Test]
    public async Task Filters_and_what_customers_learn()
    {
        var brand = await _one.AddBrandAsync();
        var (gloves, boards) = (await _one.AddTypeAsync(), await _one.AddTypeAsync());
        var soldOut = await _one.AddProductAsync("A", 1, stock: 0, brandId: brand.Id, typeId: gloves.Id);
        var few = await _one.AddProductAsync("B", 2, stock: 5, brandId: brand.Id, typeId: gloves.Id);
        var many = await _one.AddProductAsync("C", 3, stock: 6, brandId: brand.Id, typeId: boards.Id);
        var hidden = await _one.AddProductAsync("D", 4, stock: 1, isActive: false, brandId: brand.Id, typeId: boards.Id);

        var page = await _one.Visitor.GetAsync<PaginationDTO<ProductListItemDTO>>($"/api/products?brandId={brand.Id}");
        Assert.That(page.Items.Select(p => (p.Id, p.Brand, p.Type, p.PictureId, p.Availability)), Is.EqualTo(new[]
        {
            (soldOut.Id, brand.Name, gloves.Name, (Guid?)null, Availability.SoldOut), (few.Id, brand.Name, gloves.Name, null, Availability.LowStock),
            (many.Id, brand.Name, boards.Name, null, Availability.InStock)
        }));
        Assert.That(page.Count, Is.EqualTo(12), "the default");
        Assert.That(await namesAsync($"brandId={brand.Id}&typeId={boards.Id}"), Is.EqualTo(new[] { "C" }));
        Assert.That(await namesAsync($"brandId={Guid.NewGuid()}"), Is.Empty);

        Assert.That((await _one.Visitor.GetAsync<ProductDTO>($"/api/products/{soldOut.Id}")).Stock, Is.Zero);
        Assert.That((await _one.Visitor.GetAsync<ProductDTO>($"/api/products/{few.Id}")).Stock, Is.EqualTo(5));
        Assert.That((await _one.Visitor.GetAsync<ProductDTO>($"/api/products/{many.Id}")).Stock, Is.Null);
        Assert.That(await _one.Visitor.TryAsync(HttpMethod.Get, $"/api/products/{hidden.Id}"), Is.EqualTo("404 ProductNotFound"));
        Assert.That((await _one.Admin.GetAsync<AdminProductDTO>($"/api/admin/products/{hidden.Id}")).Stock, Is.EqualTo(1));

        foreach (var (filter, found) in new[] { ("", "A B C D"), ("&isActive=true", "A B C"), ("&isActive=false", "D"), ("&lowStock=true", "A B D"),
            ("&lowStock=false", "A B C D"), ("&lowStock=true&isActive=true&typeId=" + gloves.Id, "A B"), ("&orderBy=Price&orderByAsc=false&count=2", "D C") })
        {
            var forAdmin = await _one.Admin.GetAsync<PaginationDTO<AdminProductDTO>>($"/api/admin/products?brandId={brand.Id}{filter}");
            Assert.That(string.Join(' ', forAdmin.Items.Select(p => p.Name)), Is.EqualTo(found), filter);
        }
    }

    [Test]
    public async Task Stock_never_goes_below_zero()
    {
        var product = await _one.AddProductAsync(stock: 0);
        var path = $"/api/admin/products/{product.Id}/stock";
        for (var round = 0; round < 10; round++)
        {
            await _one.Admin.CallAsync<AdminProductDTO>(HttpMethod.Post, path, new { change = 1 });
            var taken = await Task.WhenAll(new[] { _one, _two }.Select(c => Task.Run(() => c.Admin.TryAsync(HttpMethod.Post, path, new { change = -1 }))));
            Assert.That(taken, Is.EquivalentTo(new[] { "200", "409 StockWouldBeNegative" }));
        }
        // Ten more from two servers at once, and none of them is lost.
        await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Task.Run(() =>
            (i % 2 == 0 ? _one : _two).Admin.CallAsync<AdminProductDTO>(HttpMethod.Post, path, new { change = 2 }))));
        Assert.That((await _one.Admin.GetAsync<AdminProductDTO>($"/api/admin/products/{product.Id}")).Stock, Is.EqualTo(20));
        Assert.That(await _one.Admin.TryAsync(HttpMethod.Post, path, new { change = -21 }), Is.EqualTo("409 StockWouldBeNegative"));
        Assert.That(await _one.Admin.TryAsync(HttpMethod.Post, $"/api/admin/products/{Guid.NewGuid()}/stock", new { change = 1 }),
            Is.EqualTo("404 ProductNotFound"));

        await using (var db = _shop.Database.Open())
            await db.Products.Where(p => p.Id == product.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, int.MaxValue - 5));
        Assert.That(await _one.Admin.TryAsync(HttpMethod.Post, path, new { change = 6 }), Is.EqualTo("400 InvalidInput"), "more than the column can hold");
        Assert.That((await _one.Admin.CallAsync<AdminProductDTO>(HttpMethod.Post, path, new { change = 5 })).Stock, Is.EqualTo(int.MaxValue));
    }

    [TestCase("brands", "BrandNotFound", "BrandInUse")]
    [TestCase("product-types", "ProductTypeNotFound", "ProductTypeInUse")]
    public async Task Names_are_unique_and_only_unused_ones_can_go(string kind, string notFound, string inUse)
    {
        var (path, word) = ($"/api/admin/{kind}", $"{Guid.NewGuid():N}");
        var peak = await _one.Admin.CallAsync<CatalogNameDTO>(HttpMethod.Post, path, new { name = $"  Péak {word} " });
        Assert.That(peak.Name, Is.EqualTo($"Péak {word}"));
        // Other capital letters, and an accent as a character of its own.
        foreach (var same in new[] { $"PÉAK {word.ToUpperInvariant()}", $"pe\u0301ak {word}" })
            Assert.That(await _two.Admin.TryAsync(HttpMethod.Post, path, new { name = same }), Is.EqualTo("409 NameTaken"));
        var other = await _one.Admin.CallAsync<CatalogNameDTO>(HttpMethod.Post, path, new { name = $"Peak {word}" }); // without the accent
        Assert.That(await _one.Admin.TryAsync(HttpMethod.Put, $"{path}/{other.Id}", new { name = $"péak {word}" }), Is.EqualTo("409 NameTaken"));
        Assert.That((await _one.Admin.CallAsync<CatalogNameDTO>(HttpMethod.Put, $"{path}/{peak.Id}", new { name = $"PÉAK {word}" })).Name,
            Is.EqualTo($"PÉAK {word}"), "its own name with other capital letters");
        Assert.That((await _one.Visitor.GetAsync<CatalogNameDTO[]>($"/api/{kind}")).Where(n => n.Name.EndsWith(word, StringComparison.Ordinal)).Select(n => n.Id),
            Is.EqualTo(new[] { other.Id, peak.Id }));

        var product = await _one.AddProductAsync(brandId: kind == "brands" ? peak.Id : null, typeId: kind == "brands" ? null : peak.Id);
        Assert.That(await _one.Admin.TryAsync(HttpMethod.Delete, $"{path}/{peak.Id}"), Is.EqualTo($"409 {inUse}"));
        await _one.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, $"/api/admin/products/{product.Id}",
            kind == "brands" ? TestCatalog.InputOf(product, brandId: other.Id) : TestCatalog.InputOf(product, typeId: other.Id));
        Assert.That(await _one.Admin.TryAsync(HttpMethod.Delete, $"{path}/{peak.Id}"), Does.StartWith("20"));
        foreach (var method in new[] { HttpMethod.Delete, HttpMethod.Put })
            Assert.That(await _one.Admin.TryAsync(method, $"{path}/{peak.Id}", new { name = "Gone" }), Is.EqualTo($"404 {notFound}"));
        Assert.That(await _one.Admin.TryAsync(HttpMethod.Put, $"/api/admin/products/{product.Id}",
            kind == "brands" ? TestCatalog.InputOf(product, brandId: peak.Id) : TestCatalog.InputOf(product, typeId: peak.Id)), Is.EqualTo($"404 {notFound}"));
    }

    [Test]
    public async Task Two_administrators_at_once_make_one_brand()
    {
        for (var round = 0; round < 5; round++)
        {
            var name = $"{Guid.NewGuid():N}";
            var made = await Task.WhenAll(new[] { _one, _two }.Select(c => Task.Run(() => c.Admin.TryAsync(HttpMethod.Post, "/api/admin/brands", new { name }))));
            Assert.That(made, Is.EquivalentTo(new[] { "200", "409 NameTaken" }));
        }
    }

    [Test]
    public async Task A_brand_that_goes_while_a_product_takes_it()
    {
        var typeId = (await _one.AddTypeAsync()).Id;
        for (var round = 0; round < 10; round++)
        {
            var brand = (await _one.AddBrandAsync()).Id;
            var outcomes = await Task.WhenAll(
                Task.Run(() => _one.Admin.TryAsync(HttpMethod.Post, "/api/admin/products", TestCatalog.Input("Gloves", 1, 1, true, brand, typeId))),
                Task.Run(() => _two.Admin.TryAsync(HttpMethod.Delete, $"/api/admin/brands/{brand}")));
            Assert.That(outcomes, Is.EqualTo(new[] { "200", "409 BrandInUse" }).Or.EqualTo(new[] { "404 BrandNotFound", "200" }));
        }
    }

    [TestCase("brands", true)]
    [TestCase("brands", false)]
    [TestCase("product-types", true)]
    [TestCase("product-types", false)]
    public async Task A_name_whose_deletion_and_a_product_wait_for_each_other(string kind, bool isProductSaved)
    {
        var product = await _one.AddProductAsync();
        var (brandId, typeId) = ((await _one.AddBrandAsync()).Id, (await _one.AddTypeAsync()).Id);
        await using var db = _shop.Database.Open();
        await using var transaction = await TestEngineDatabase.BeginWinnerAsync(db);
        await db.Products.Where(p => p.Id == product.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.BrandId, brandId).SetProperty(p => p.ProductTypeId, typeId));
        var (id, inUse) = kind == "brands" ? (brandId, "409 BrandInUse") : (typeId, "409 ProductTypeInUse");
        var deletion = Task.Run(() => _two.Admin.TryAsync(HttpMethod.Delete, $"/api/admin/{kind}/{id}"));
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        Assert.That(deletion.IsCompleted, Is.False, "it did not wait for the product");

        await db.Brands.Where(b => b.Id == brandId).ExecuteUpdateAsync(s => s.SetProperty(b => b.Name, "New name"));
        await db.ProductTypes.Where(t => t.Id == typeId).ExecuteUpdateAsync(s => s.SetProperty(t => t.Name, "New name"));
        await (isProductSaved ? transaction.CommitAsync() : transaction.RollbackAsync());
        Assert.That(await deletion, isProductSaved ? Is.EqualTo(inUse) : Does.StartWith("20"));
    }

    [Test]
    public async Task Two_uploads_at_once_do_not_make_a_ninth_picture()
    {
        using var meeting = new MeetingProcessor();
        await using var shop = new TestShop(type) { AddServices = services => services.AddSingleton<IPictureProcessor>(meeting) };
        TestCatalog[] servers = [new(shop.StartServer()), new(shop.StartServer())];
        for (var round = 0; round < 3; round++)
        {
            var product = await servers[0].AddProductAsync();
            await using (var db = shop.Database.Open())
            {
                db.ProductPictures.AddRange(Enumerable.Range(1, 7).Select(i => new ProductPicture
                {
                    ProductId = product.Id,
                    Position = i,
                    FileKey = $"pictures/{i}",
                    Width = 1,
                    Height = 1
                }));
                await db.SaveChangesAsync();
            }
            var uploads = await Task.WhenAll(servers.Select(s => Task.Run(() => s.TryPictureAsync(product.Id, [1]))));
            Assert.That(uploads, Is.EquivalentTo(new[] { "200", "409 PictureLimitReached" }));
            Assert.That((await servers[1].Admin.GetAsync<AdminProductDTO>($"/api/admin/products/{product.Id}")).PictureIds, Has.Count.EqualTo(8));
        }
    }

    private async Task<string[]> namesAsync(string query) =>
        [.. (await _one.Visitor.GetAsync<PaginationDTO<ProductListItemDTO>>($"/api/products?{query}")).Items.Select(p => p.Name)];

    /// <summary>Lets an upload go on only when a second one is as far as it is. Both have passed the check at the beginning then.</summary>
    private sealed class MeetingProcessor : IPictureProcessor, IDisposable
    {
        private readonly Barrier _both = new(2);

        public void Dispose() => _both.Dispose();

        public Task<ProcessedPicture> ProcessAsync(Stream content, CancellationToken cancelToken) => Task.Run(() =>
        {
            Assert.That(_both.SignalAndWait(TimeSpan.FromSeconds(30), cancelToken), "the second upload did not come");
            return new ProcessedPicture(new Dictionary<string, byte[]> { ["320.webp"] = [1] }, 1, 1);
        }, cancelToken);
    }
}
