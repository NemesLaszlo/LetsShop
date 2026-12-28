using LetsShop.Common.Services.Audit;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Harness.StandIns;
using LetsShop.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Catalog;

/// <summary>Each change of the catalog is in the audit once, and what changed nothing is not.</summary>
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class CatalogAuditTests : IAsyncDisposable
{
    private readonly TestAuditService _audit = new();
    private readonly TestApp _app;
    private readonly TestCatalog _catalog;

    public CatalogAuditTests()
    {
        _app = new()
        {
            AddServices = services =>
            {
                TestLogin.Add(services);
                services.AddSingleton<IShopAuditService>(_audit);
            }
        };
        _catalog = new(_app);
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    [Test]
    public async Task Brands_and_types()
    {
        foreach (var (path, kind) in new[] { ("/api/admin/brands", "Brand"), ("/api/admin/product-types", "ProductType") })
        {
            var made = await _catalog.Admin.CallAsync<CatalogNameDTO>(HttpMethod.Post, path, new { name = " Peak " });
            await writtenAsync($"{kind}Created Peak");
            foreach (var _ in new[] { 1, 2 }) // the second time it has this name already
                await _catalog.Admin.CallAsync<CatalogNameDTO>(HttpMethod.Put, $"{path}/{made.Id}", new { name = "Summit" });
            await writtenAsync($"{kind}Renamed Summit Name: Peak > Summit");
            await _catalog.Admin.TryAsync(HttpMethod.Delete, $"{path}/{made.Id}");
            await writtenAsync($"{kind}Deleted Summit");
            await _catalog.Admin.TryAsync(HttpMethod.Delete, $"{path}/{made.Id}");
            await writtenAsync();
        }
    }

    [Test]
    public async Task Products_and_stock()
    {
        var (brand, type) = (await _catalog.AddBrandAsync("Peak"), await _catalog.AddTypeAsync("Gloves"));
        await writtenAsync("BrandCreated Peak", "ProductTypeCreated Gloves");
        var product = await _catalog.AddProductAsync("Warm Gloves", 1099, 10, true, brand.Id, type.Id);
        await writtenAsync("ProductCreated Warm Gloves Name:  > Warm Gloves, Price:  > 10.99 USD, Active:  > True");

        var path = $"/api/admin/products/{product.Id}";
        await _catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, path, TestCatalog.InputOf(product));
        await writtenAsync();
        product = await _catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, path,
            TestCatalog.InputOf(product, name: "Thick Gloves", price: 129900, isActive: false));
        await writtenAsync("ProductChanged Thick Gloves Name: Warm Gloves > Thick Gloves, Price: 10.99 USD > 1,299.00 USD, Active: True > False");
        var (otherBrand, otherType) = (await _catalog.AddBrandAsync("Summit"), await _catalog.AddTypeAsync("Mittens"));
        await writtenAsync("BrandCreated Summit", "ProductTypeCreated Mittens");
        product = await _catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, path,
            TestCatalog.InputOf(product, description: "A secret text", brandId: otherBrand.Id, typeId: otherType.Id));
        Assert.That((product.Description, product.Brand.Name, product.Type.Name), Is.EqualTo(("A secret text", "Summit", "Mittens")));
        await writtenAsync("ProductChanged Thick Gloves Description, Brand, Type");

        await _catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Post, $"{path}/stock", new { change = 5, note = " A delivery " });
        await writtenAsync("StockChanged Thick Gloves Change:  > +5, Stock: 10 > 15, Note:  > A delivery");
        await _catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Post, $"{path}/stock", new { change = -15 });
        await writtenAsync("StockChanged Thick Gloves Change:  > -15, Stock: 15 > 0");
        await _catalog.Admin.TryAsync(HttpMethod.Post, $"{path}/stock", new { change = -1 });
        await _catalog.Admin.TryAsync(HttpMethod.Post, $"{path}/stock", new { change = 0 });
        await writtenAsync();
    }

    [Test]
    public async Task Pictures()
    {
        var product = await _catalog.AddProductAsync();
        _seen = _audit.Entries.Count;
        await _catalog.AddPictureAsync(product.Id, TestPictures.Png(4, 4));
        await writtenAsync("PictureAdded Warm Gloves");
        await _catalog.TryPictureAsync(product.Id, [1]);
        await writtenAsync();
        var ids = (await _catalog.AddPictureAsync(product.Id, TestPictures.Png(4, 4))).PictureIds;
        await writtenAsync("PictureAdded Warm Gloves");
        foreach (var _ in new[] { 1, 2 }) // the second time they have this order already
            await _catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, $"/api/admin/products/{product.Id}/pictures/order",
                new { pictureIds = ids.Reverse() });
        await writtenAsync("PicturesOrdered Warm Gloves");
        foreach (var _ in new[] { 1, 2 })
            await _catalog.Admin.TryAsync(HttpMethod.Delete, $"/api/admin/pictures/{ids[0]}");
        await writtenAsync("PictureRemoved Warm Gloves");
    }

    private int _seen;

    /// <summary>What came since the last call.</summary>
    private Task writtenAsync(params string[] expected)
    {
        var entries = _audit.Entries.Skip(_seen).ToArray();
        _seen += entries.Length;
        Assert.That(entries.Select(e => $"{e.Kind} {e.Target} {string.Join(", ", e.Changes.Select(describe))}".TrimEnd()), Is.EqualTo(expected));
        Assert.That(entries.Select(e => e.Actor), Has.All.EqualTo(AuditedActor.Administrator));
        return Task.CompletedTask;

        static string describe(AuditedChange change) =>
            change is { Old: null, New: null } ? change.Field : $"{change.Field}: {change.Old} > {change.New}";
    }
}
