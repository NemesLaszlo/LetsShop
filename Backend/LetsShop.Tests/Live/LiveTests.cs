using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using LetsShop.Database;
using LetsShop.Services.Email.Services;
using LetsShop.Services.FileStorage.Services;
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

    [TestCase(DbType.Postgres, null)]
    [TestCase(DbType.Postgres, "app")]
    [TestCase(DbType.SqlServer, null)]
    [TestCase(DbType.SqlServer, "app")]
    [TestCase(DbType.MySql, null)]
    public async Task Servers_that_start_together_share_a_database(DbType type, string? schema)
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
            ("FileStorage:AzureBlob:Endpoint", "http://127.0.0.1:32100/devstoreaccount1"),
            ("FileStorage:AzureBlob:Container", _name.Replace('_', '-')), ("FileStorage:AzureBlob:Folder", folder));
        await checkStoreAsync(app);
    }

    [Test]
    public async Task A_store_that_refuses_the_key_is_degraded()
    {
        await using var app = new TestApp(LiveServers.Minio("any", secretKey: "wrong"));
        var ready = await app.CreateClient().GetAsync("/health/ready");
        Assert.That(ready.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await ready.Content.ReadAsStringAsync(), Does.Contain("\"files\":\"Degraded\""));
    }

    [Test]
    public async Task A_mail_arrives()
    {
        await using var app = new TestApp(("EmailSettings:Host", "127.0.0.1"), ("EmailSettings:Port", "32025"),
            ("EmailSettings:SenderAddress", "no-reply@example.com"));
        Assert.That(await app.Services.GetRequiredService<IEmailSender>().SendAsync(new("ada@example.com", _name, "Hello"), CancellationToken.None), Is.True);
        using var inbox = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:32080") };
        Assert.That(async () => (await inbox.GetFromJsonAsync<JsonNode>("/api/messages?pageSize=100"))!["results"]!.AsArray().Select(m => (string?)m!["subject"]),
            Does.Contain(_name).After(5000, 100));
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
