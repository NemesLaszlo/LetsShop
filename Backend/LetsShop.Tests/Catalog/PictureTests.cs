using System.Collections.Concurrent;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Settings;
using LetsShop.Database;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.Catalog.Services.Pictures;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsShop.Tests.Catalog;

[Parallelizable(ParallelScope.All)]
public class PictureTests
{
    private const int MegaByte = 1024 * 1024;

    [Test]
    public async Task The_rules_for_all_stores_hold_in_a_folder()
    {
        await using var app = new TestApp { AddServices = TestLogin.Add };
        await PictureRules.CheckAsync(app);
    }

    [Test]
    public async Task What_somebody_sends_is_checked()
    {
        await using var shop = new TestShop(InternalDbType.Sqlite); // a real server, because only that one counts the bytes
        var catalog = new TestCatalog(shop.StartServer());
        var product = await catalog.AddProductAsync();
        var path = $"/api/admin/products/{product.Id}/pictures";
        Assert.That(await catalog.TryPictureAsync(product.Id, "only a text"u8.ToArray()), Is.EqualTo("400 PictureNotAPicture"));
        Assert.That(await catalog.TryPictureAsync(product.Id, TestPictures.Promising(10_000, 5_000)), Is.EqualTo("400 PictureTooManyPixels"));
        Assert.That(await catalog.TryPictureAsync(product.Id, new byte[10 * MegaByte]), Is.EqualTo("400 PictureNotAPicture"), "as large as allowed");
        Assert.That(await catalog.TryPictureAsync(product.Id, new byte[10 * MegaByte + 1]), Is.EqualTo("413 PictureTooLarge"));
        Assert.That(await catalog.TryPictureAsync(product.Id, new byte[11 * MegaByte]), Is.EqualTo("413 PictureTooLarge"));
        Assert.That(await catalog.Admin.TryAsync(HttpMethod.Post, path, new MultipartFormDataContent { { new StringContent("a"), "other" } }),
            Is.EqualTo("400 InvalidInput"));

        // Without saying how large it is. Hardly more than the limit, because the server closes the connection when it has seen enough.
        // The picture itself is fine, so only the size of the request can be the reason.
        var form = TestCatalog.Upload(TestPictures.Png(4, 4));
        form.Add(new ByteArrayContent(new byte[10 * MegaByte + 64 * 1024]), "other", "other.bin");
        using var unknown = new HttpRequestMessage(HttpMethod.Post, path) { Content = form };
        unknown.Headers.TransferEncodingChunked = true;
        Assert.That(await ApiCalls.OutcomeAsync(await catalog.Admin.SendAsync(unknown)), Is.EqualTo("413 PictureTooLarge"));
        Assert.That((await catalog.Admin.GetAsync<AdminProductDTO>($"/api/admin/products/{product.Id}")).PictureIds, Is.Empty);
    }

    [Test]
    public async Task A_product_that_is_full_refuses_before_the_file_arrives()
    {
        await using var shop = new TestShop(InternalDbType.Sqlite);
        var server = shop.StartServer();
        var catalog = new TestCatalog(server);
        var product = await catalog.AddProductAsync();
        for (var i = 0; i < 8; i++)
            await catalog.AddPictureAsync(product.Id, TestPictures.Png(4, 4));
        // Too large and no picture, but nobody has looked at that yet.
        Assert.That(await catalog.TryPictureAsync(product.Id, new byte[11 * MegaByte]), Is.EqualTo("409 PictureLimitReached"));
        Assert.That(await catalog.TryPictureAsync(Guid.NewGuid(), new byte[11 * MegaByte]), Is.EqualTo("404 ProductNotFound"));
    }

    [Test]
    public async Task A_busy_server_says_when_to_come_back()
    {
        await using var app = new TestApp { AddServices = TestLogin.Add };
        var catalog = new TestCatalog(app);
        var product = await catalog.AddProductAsync();
        var gate = app.Services.GetRequiredService<PictureGate>();
        using var end = new ManualResetEventSlim();
        var others = Enumerable.Range(0, 8).Select(_ => gate.RunAsync(() => end.Wait(TimeSpan.FromSeconds(30)), CancellationToken.None)).ToArray();
        var busy = await catalog.Admin.PostAsync($"/api/admin/products/{product.Id}/pictures", TestCatalog.Upload(TestPictures.Png(4, 4)));
        Assert.That(await ApiCalls.OutcomeAsync(busy), Is.EqualTo("429 PictureBusy"));
        Assert.That(busy.Headers.RetryAfter!.Delta, Is.EqualTo(TimeSpan.FromSeconds(5)));
        end.Set();
        await Task.WhenAll(others);
        Assert.That((await catalog.AddPictureAsync(product.Id, TestPictures.Png(4, 4))).PictureIds, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Without_the_file_store_everything_else_goes_on()
    {
        using var data = new TempFolder();
        var log = new ConcurrentQueue<string>();
        await using var app = new TestApp(data.Path)
        {
            AddServices = services =>
            {
                TestLogin.Add(services);
                services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(log));
            }
        };
        var catalog = new TestCatalog(app);
        var product = await catalog.AddProductAsync();
        var picture = (await catalog.AddPictureAsync(product.Id, TestPictures.Png(4, 4))).PictureIds.Single();
        Directory.Move(data.PathOf("FileStorage"), data.PathOf("away"));

        for (var i = 0; i < 5; i++)
            Assert.That(await catalog.Visitor.TryAsync(HttpMethod.Get, $"/api/pictures/{picture}/320"), Is.EqualTo("503 FileStoreUnavailable"));
        var error = await catalog.Visitor.GetAsync($"/api/pictures/{picture}/320");
        Assert.That(error.Headers.CacheControl?.Public, Is.Not.True, "nobody keeps the error for a year");
        Assert.That(await catalog.TryPictureAsync(product.Id, TestPictures.Png(4, 4)), Is.EqualTo("503 FileStoreUnavailable"));
        Assert.That(Directory.Exists(data.PathOf("FileStorage")), Is.False, "nothing was written where the store belongs");
        Assert.That(log.Count(m => m.StartsWith("The file store does not answer", StringComparison.Ordinal)), Is.EqualTo(1));
        Assert.That((await catalog.Visitor.GetAsync<ProductDTO>($"/api/products/{product.Id}")).PictureIds, Is.EqualTo(new[] { picture }));

        Directory.Move(data.PathOf("away"), data.PathOf("FileStorage"));
        Assert.That(await catalog.Visitor.TryAsync(HttpMethod.Get, $"/api/pictures/{picture}/320"), Is.EqualTo("200"));
    }

    [Test]
    public async Task What_is_removed_while_the_store_is_away_does_not_come_back_with_it()
    {
        using var data = new TempFolder();
        var clock = new TestClock(TestRows.Now);
        await using var app = new TestApp(data.Path)
        {
            AddServices = services =>
            {
                TestLogin.Add(services);
                services.AddSingleton<TimeProvider>(clock);
            }
        };
        var catalog = new TestCatalog(app);
        var product = await catalog.AddProductAsync();
        var (gone, kept) = (await addAsync(), await addAsync());
        Directory.Move(data.PathOf("FileStorage"), data.PathOf("away"));
        Assert.That(await catalog.Admin.TryAsync(HttpMethod.Delete, $"/api/admin/pictures/{gone}"), Is.EqualTo("200"), "for everybody it is gone");
        Assert.That(await catalog.TryPictureAsync(product.Id, TestPictures.Png(4, 4)), Is.EqualTo("503 FileStoreUnavailable"));
        clock.Now += TimeSpan.FromHours(2);
        Assert.That(await cleanUpAsync(app), Is.Zero, "the rows stay until the files are gone");

        Directory.Move(data.PathOf("away"), data.PathOf("FileStorage"));
        Assert.That(Directory.GetDirectories(data.PathOf("FileStorage/pictures")), Has.Length.EqualTo(2));
        Assert.That(await cleanUpAsync(app), Is.EqualTo(2), "the picture and the upload");
        Assert.That(Directory.GetDirectories(data.PathOf("FileStorage/pictures")).Select(Path.GetFileName), Is.EqualTo(new[] { $"{kept:N}" }));
        Assert.That(await cleanUpAsync(app), Is.Zero);

        async Task<Guid> addAsync() => (await catalog.AddPictureAsync(product.Id, TestPictures.Png(4, 4))).PictureIds[^1];
    }

    [Test]
    public async Task The_files_of_an_upload_that_cannot_be_saved_are_deleted_later()
    {
        using var data = new TempFolder();
        var clock = new TestClock(TestRows.Now);
        await using var app = new TestApp(data.Path)
        {
            AddServices = services =>
            {
                TestLogin.Add(services);
                services.AddScoped<IShopAuditService, BrokenAudit>();
                services.AddSingleton<TimeProvider>(clock);
            }
        };
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            db.Products.Add(TestRows.Product());
            await db.SaveChangesAsync();
        }
        var catalog = new TestCatalog(app);
        var product = (await catalog.Visitor.GetAsync<CommonLibraries.PaginationDTO<ProductListItemDTO>>("/api/products")).Items.Single();
        Assert.That(await catalog.TryPictureAsync(product.Id, TestPictures.Png(4, 4)), Is.EqualTo("500 Unexpected"));
        clock.Now += PictureCleanUp.KeptFor - TimeSpan.FromSeconds(1);
        Assert.That(await cleanUpAsync(app), Is.Zero, "the upload could still be running");
        Assert.That(Directory.GetFiles(data.PathOf("FileStorage"), "*", SearchOption.AllDirectories), Has.Length.EqualTo(3));
        clock.Now += TimeSpan.FromSeconds(1);
        Assert.That(await cleanUpAsync(app), Is.EqualTo(1));
        Assert.That(Directory.GetFiles(data.PathOf("FileStorage"), "*", SearchOption.AllDirectories), Is.Empty);
        await using var after = app.Services.CreateAsyncScope();
        Assert.That(await after.ServiceProvider.GetRequiredService<AppDb>().ProductPictures.CountAsync(), Is.Zero);
    }

    private static async Task<int> cleanUpAsync(TestApp app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PictureCleanUpService>().CleanUpAsync(CancellationToken.None);
    }

    private sealed class BrokenAudit : IShopAuditService
    {
        public void Add(AuditKind kind, string target, IReadOnlyCollection<AuditedChange>? changes, AuditedActor actor) =>
            throw new InvalidOperationException("The audit is broken.");
    }
}
