using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;

namespace LetsShop.Tests.Catalog;

/// <summary>What the catalog does not take.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class CatalogInputTests
{
    private readonly TestApp _app = new() { AddServices = TestLogin.Add };

    [OneTimeTearDown]
    public ValueTask Stop() => _app.DisposeAsync();

    [TestCase("count=49")]
    [TestCase("count=100000")]
    [TestCase("count=0")]
    [TestCase("offset=-1")]
    [TestCase("search=a")]
    [TestCase("search=%00%00")]
    [TestCase("orderBy=Stock")]
    [TestCase("brandId=peak")]
    public async Task A_query(string query)
    {
        var catalog = new TestCatalog(_app);
        Assert.That(await catalog.Visitor.TryAsync(HttpMethod.Get, $"/api/products?{query}"), Is.EqualTo("400 InvalidInput"));
        Assert.That(await catalog.Admin.TryAsync(HttpMethod.Get, $"/api/admin/products?{query}"), Is.EqualTo("400 InvalidInput"));
    }

    [Test]
    public async Task A_long_search_and_an_empty_one()
    {
        var visitor = new TestCatalog(_app).Visitor;
        Assert.That(await visitor.TryAsync(HttpMethod.Get, $"/api/products?search={new string('a', 200)}"), Is.EqualTo("400 InvalidInput"));
        Assert.That(await visitor.TryAsync(HttpMethod.Get, $"/api/products?search={new string('a', 50)}"), Is.EqualTo("200"));
        Assert.That(await visitor.TryAsync(HttpMethod.Get, "/api/products?search=&count=&offset="), Is.EqualTo("200"));
    }

    [Test]
    public async Task A_name()
    {
        var admin = new TestCatalog(_app).Admin;
        foreach (var name in new[] { "", "   ", "a\0b", "a\nb", new string('a', 101) })
            Assert.That(await admin.TryAsync(HttpMethod.Post, "/api/admin/brands", new { name }), Is.EqualTo("400 InvalidInput"), name);
    }

    [Test]
    public async Task A_product()
    {
        var catalog = new TestCatalog(_app);
        var (brand, type) = ((await catalog.AddBrandAsync()).Id, (await catalog.AddTypeAsync()).Id);
        foreach (var (input, expected) in new[]
        {
            (TestCatalog.Input("", 1, 1, true, brand, type), "400 InvalidInput"),
            (TestCatalog.Input("Gloves", 0, 1, true, brand, type), "400 InvalidInput"),
            (TestCatalog.Input("Gloves", 100_000_000, 1, true, brand, type), "400 InvalidInput"),
            (TestCatalog.Input("Gloves", 1, -1, true, brand, type), "400 InvalidInput"),
            (TestCatalog.Input("Gloves", 1, 1, true, Guid.NewGuid(), type), "404 BrandNotFound"),
            (TestCatalog.Input("Gloves", 1, 1, true, brand, Guid.NewGuid()), "404 ProductTypeNotFound"),
            (TestCatalog.Input("Gloves", 1, 1, true, brand, type), "200")
        })
            Assert.That(await catalog.Admin.TryAsync(HttpMethod.Post, "/api/admin/products", input), Is.EqualTo(expected));
        var product = await catalog.AddProductAsync();
        var described = await catalog.Admin.CallAsync<AdminProductDTO>(HttpMethod.Put, $"/api/admin/products/{product.Id}",
            TestCatalog.InputOf(product, description: "One line.\r\n\tAnother one."));
        Assert.That(described.Description, Is.EqualTo("One line.\r\n\tAnother one."));
        Assert.That(described.Stock, Is.EqualTo(10), "only a step changes the stock");
    }
}
