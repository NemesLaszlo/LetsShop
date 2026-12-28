using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using LetsShop.Common.Services.Payments;
using LetsShop.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsShop.Tests;

/// <summary>What the shop says about itself, and how it takes payments.</summary>
[Parallelizable(ParallelScope.All)]
public class ShopTests
{
    private const string TestKeys = "StripeSettings:SecretKey=sk_test_fake;StripeSettings:PublishableKey=pk_test_fake";
    private const string RestrictedTestKeys = "StripeSettings:SecretKey=rk_test_fake;StripeSettings:PublishableKey=pk_test_fake";
    private const string LiveKeys = "StripeSettings:SecretKey=sk_live_fake;StripeSettings:PublishableKey=pk_live_fake;StripeSettings:WebhookSecret=whsec_fake";
    private const string RestrictedLiveKeys =
        "StripeSettings:SecretKey=rk_live_fake;StripeSettings:PublishableKey=pk_live_fake;StripeSettings:WebhookSecret=whsec_fake";
    private const string DemoPayment = "ShopSettings:DemoPayment=true";

    [TestCase("", PaymentMode.NotConfigured, false, """{"mode":"NotConfigured","publishableKey":null,"isTest":null}""")]
    [TestCase(DemoPayment, PaymentMode.Demo, false, """{"mode":"Demo","publishableKey":null,"isTest":null}""")]
    [TestCase(TestKeys, PaymentMode.Stripe, false, """{"mode":"Stripe","publishableKey":"pk_test_fake","isTest":true}""")]
    [TestCase(RestrictedTestKeys, PaymentMode.Stripe, false, """{"mode":"Stripe","publishableKey":"pk_test_fake","isTest":true}""")]
    [TestCase(LiveKeys, PaymentMode.Stripe, true, """{"mode":"Stripe","publishableKey":"pk_live_fake","isTest":false}""")]
    [TestCase(RestrictedLiveKeys, PaymentMode.Stripe, true, """{"mode":"Stripe","publishableKey":"pk_live_fake","isTest":false}""")]
    [TestCase($"{TestKeys};{DemoPayment}", PaymentMode.Stripe, false, """{"mode":"Stripe","publishableKey":"pk_test_fake","isTest":true}""")]
    public async Task The_settings_decide_how_the_shop_takes_payments(string settings, PaymentMode mode, bool isLive, string answer)
    {
        await using var app = start([], settings);
        var answered = await app.CreateClient().GetStringAsync("/api/app");
        var payments = app.Services.GetRequiredService<IPaymentModeService>();
        Assert.That((payments.Mode, payments.IsLive), Is.EqualTo((mode, isLive)));
        Assert.That(JsonNode.Parse(answered)!["payments"]!.ToJsonString(), Is.EqualTo(answer));
        Assert.That(answered, Does.Not.Contain("sk_").And.Not.Contain("rk_").And.Not.Contain("whsec_"));
    }

    [TestCase("", "Payments: NotConfigured", 0)]
    [TestCase(DemoPayment, "Payments: Demo", 0)]
    [TestCase(LiveKeys, "Payments: Stripe with live keys", 0)]
    [TestCase(TestKeys, "Payments: Stripe with test keys", 1, "StripeSettings:WebhookSecret is empty")]
    [TestCase($"{LiveKeys};{DemoPayment}", "Payments: Stripe with live keys", 1, "ShopSettings:DemoPayment is ignored")]
    public async Task The_log_says_how_the_shop_takes_payments(string settings, string line, int warnings, string warning = "")
    {
        var log = new ConcurrentQueue<string>();
        await using var app = start(log, settings);
        app.CreateClient();
        Assert.That(log, Has.One.EqualTo(line));
        var written = log.Where(l => l.StartsWith("StripeSettings:", StringComparison.Ordinal) || l.StartsWith("ShopSettings:", StringComparison.Ordinal)).ToArray();
        Assert.That(written, Has.Length.EqualTo(warnings).And.All.StartsWith(warning));
        Assert.That(log, Has.None.Contains("_fake"), "no key");
    }

    [Test]
    public async Task The_shop_describes_itself_to_everybody()
    {
        await using var app = new TestApp();
        var info = (await app.CreateClient().GetFromJsonAsync<JsonObject>("/api/app"))!;
        Assert.That(info["version"]!.GetValue<string>(), Does.Match(@"^\d+\.\d+\.\d+$"));
        Assert.That(info["name"]!.GetValue<string>(), Is.EqualTo("LetsShop"));
        Assert.That(info["logo"], Is.Null);
        Assert.That(info["shop"]!.ToJsonString(), Is.EqualTo("""
            {"currency":"usd","currencyDigits":2,"countries":["US"],"reservationMinutes":30,"links":{"contact":null,"terms":null,"privacy":null,"returns":null}}
            """));
    }

    [Test]
    public async Task The_shop_describes_itself_as_the_settings_say()
    {
        await using var app = start([], "ShopSettings:Currency=jpy;ShopSettings:Countries=jp, US;ShopSettings:ReservationMinutes=45;"
            + "ShopSettings:ReturnsUrl=https://example.com/returns;ShopSettings:SellerEmail=orders@example.com");
        var answered = await app.CreateClient().GetStringAsync("/api/app");
        Assert.That(JsonNode.Parse(answered)!["shop"]!.ToJsonString(), Is.EqualTo("""
            {"currency":"jpy","currencyDigits":0,"countries":["JP","US"],"reservationMinutes":45,"links":{"contact":null,"terms":null,"privacy":null,"returns":"https://example.com/returns"}}
            """));
        Assert.That(answered, Does.Not.Contain("orders@example.com"), "the address of the seller is not for visitors");
    }

    // In the environment that allows the demo payment, and without the settings of a developer.
    private static TestApp start(ConcurrentQueue<string> log, string settings) =>
        new([.. settings.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split('=', 2)).Select(s => (s[0], s[1]))])
        {
            Environment = "Demo",
            AddServices = services => services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(log))
        };
}
