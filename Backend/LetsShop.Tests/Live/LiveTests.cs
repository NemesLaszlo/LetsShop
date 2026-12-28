using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using LetsShop.Common.Settings;
using LetsShop.Services.FileStorage.Services;
using LetsShop.Tests.Catalog;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Stripe;

namespace LetsShop.Tests.Live;

/// <summary>Tests on real servers. compose.yaml in this folder starts them and tells how to run these tests.</summary>
[Category("Live")]
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class LiveTests
{
    private readonly string _name = $"test_{Guid.NewGuid():N}";

    [OneTimeSetUp]
    public static void NeedServers() => LiveServers.Need();

    [TestCase(InternalDbType.Postgres, null)]
    [TestCase(InternalDbType.Postgres, "app")]
    [TestCase(InternalDbType.MsSql, null)]
    [TestCase(InternalDbType.MsSql, "app")]
    [TestCase(InternalDbType.MySql, null)]
    public async Task Servers_that_start_together_share_a_database(InternalDbType type, string? schema)
    {
        await using var database = new TestEngineDatabase(type, schema);
        await using var one = new TestApp(database.Settings);
        await using var two = new TestApp(database.Settings);
        var answers = await Task.WhenAll(new[] { one, two }.Select(app => Task.Run(() => app.CreateClient().GetAsync("/health/ready"))));
        Assert.That(answers.Select(a => a.StatusCode), Has.All.EqualTo(HttpStatusCode.OK));
        await DatabaseRules.CheckAsync(database.Connection);
    }

    [Test]
    public async Task Redis_is_the_cache_of_all_servers()
    {
        await using var one = new TestApp(LiveServers.Redis);
        await using var two = new TestApp(LiveServers.Redis);
        Assert.That((await one.CreateClient().GetAsync("/health/ready")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await one.Services.GetRequiredService<CommonLibraries.ICache>().SetAsync(_name, ["value"], new() { SlidingExpiration = TimeSpan.FromMinutes(1) });
        Assert.That(await two.Services.GetRequiredService<CommonLibraries.ICache>().GetArrayAsync<string>(_name), Is.EqualTo(new[] { "value" }));
    }

    [Test]
    public async Task Files_go_to_MinIO([Values("", "a/folder")] string folder)
    {
        await using var app = new TestApp(LiveServers.Minio(_name.Replace('_', '-'), folder));
        await checkStoreAsync(app);
    }

    [Test]
    public async Task Files_go_to_Azure([Values("", "a/folder")] string folder)
    {
        // The account and the key are the public ones of the emulator.
        await using var app = new TestApp(("FileStorage:Type", "AzureBlob"), ("FileStorage:AzureBlob:AccountName", "devstoreaccount1"),
            ("FileStorage:AzureBlob:AccountKey", "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw=="),
            ("FileStorage:AzureBlob:Url", "http://127.0.0.1:32100/devstoreaccount1"),
            ("FileStorage:AzureBlob:ContainerName", _name.Replace('_', '-')), ("FileStorage:AzureBlob:RootPath", folder));
        await checkStoreAsync(app);
    }

    [Test]
    public async Task Pictures_go_to_MinIO()
    {
        await using var app = new TestApp(LiveServers.Minio(_name.Replace('_', '-'))) { AddServices = TestLogin.Add };
        await PictureRules.CheckAsync(app);
    }

    [Test]
    public async Task With_Redis_a_change_shows_on_all_servers_at_once()
    {
        await using var shop = new TestShop(InternalDbType.Sqlite, [.. LiveServers.Redis, ("CacheSettings:RedisCacheSettings:InstanceName", $"{_name}:")]);
        var (one, two) = (new TestCatalog(shop.StartServer()), new TestCatalog(shop.StartServer()));
        await one.AddBrandAsync("First");
        Assert.That(await two.Visitor.GetStringAsync("/api/brands"), Does.Contain("First").And.Not.Contain("Second"));
        await one.AddBrandAsync("Second");
        Assert.That(await two.Visitor.GetStringAsync("/api/brands"), Does.Contain("Second"));
    }

    [Test]
    public async Task A_store_that_refuses_the_key_is_degraded()
    {
        await using var app = new TestApp(LiveServers.Minio("any", secretKey: "wrong"));
        var ready = await app.CreateClient().GetAsync("/health/ready");
        Assert.That(ready.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await ready.Content.ReadAsStringAsync(), Does.Contain("\"files\":\"Degraded\""));
        Assert.That(() => app.Services.GetRequiredService<IFileStore>().OpenAsync("pictures/any", CancellationToken.None),
            Throws.InstanceOf<CommonLibraries.AppException>().With.Property("StatusCode").EqualTo(503));
    }

    [Test]
    public async Task A_mail_arrives()
    {
        await using var app = new TestApp(("EmailSettings:SmtpHost", "127.0.0.1"), ("EmailSettings:SmtpPort", "32025"),
            ("EmailSettings:FromEmail", "no-reply@example.com"), ("HttpSettings:PublicUrl", "https://shop.example.com"));
        var order = TestMails.Order(Random.Shared.Next(200_000, 900_000));
        await TestMails.WriteAsync(app, mails => mails.AddOrderPaidAsync(order, CancellationToken.None));
        using var inbox = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:32080") };
        JsonNode? mail = null;
        Assert.That(async () => mail = (await inbox.GetFromJsonAsync<JsonNode>("/api/messages?pageSize=100"))!["results"]!.AsArray()
            .FirstOrDefault(m => (string?)m!["subject"] == $"Order {order.Number} is paid"), Is.Not.Null.After(40_000, 200));
        Assert.That(await inbox.GetStringAsync($"/api/messages/{mail!["id"]}/html"), Does.Contain($"https://shop.example.com/orders/{order.Id}"));
        Assert.That(await inbox.GetStringAsync($"/api/messages/{mail["id"]}/plaintext"), Does.Contain("Total: 26.98 USD"));
    }

    [Test]
    public async Task The_library_of_Stripe_and_its_server_understand_each_other()
    {
        var stripe = new StripeClient(new StripeClientOptions { ApiKey = "sk_test_fake", ApiBase = LiveServers.StripeMock });
        var payment = await stripe.V1.PaymentIntents.CreateAsync(new() { Amount = 1599, Currency = "usd", AutomaticPaymentMethods = new() { Enabled = true } });
        Assert.That(payment.Id, Does.StartWith("pi_"));
        Assert.That(payment.ClientSecret, Is.Not.Empty);
    }

    private static async Task checkStoreAsync(TestApp app)
    {
        var files = app.Services.GetRequiredService<IFileStore>();
        await files.CheckAsync(CancellationToken.None); // also before the first file
        await FileStoreRules.CheckAsync(files);
    }
}
