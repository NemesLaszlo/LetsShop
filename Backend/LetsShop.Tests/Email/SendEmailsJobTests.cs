using System.Net.Http.Json;
using LetsShop.Common.Services.Mail;
using LetsShop.Database;
using LetsShop.Services.Email.Settings;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Email;

[Parallelizable(ParallelScope.All)]
public sealed class SendEmailsJobTests
{
    [Test]
    public async Task The_job_sends_by_itself()
    {
        using var smtp = new SmtpStandIn();
        await using var app = new TestApp(TestMails.SettingsFor(smtp));
        await TestMails.WriteAsync(app, mails => mails.AddOrderPaidAsync(TestMails.Order(), default));
        Assert.That(() => smtp.Mails, Has.Count.EqualTo(1).After(40_000, 100));
    }

    [Test]
    public void It_runs_every_10_seconds_without_a_setting()
    {
        var settings = new SendEmailsJobSettings();
        Assert.That((settings.Enabled, settings.IntervalSettings.Interval), Is.EqualTo((true, TimeSpan.FromSeconds(10))));
    }

    [Test]
    public async Task Without_a_mail_server_nothing_is_written()
    {
        await using var app = new TestApp(("ShopSettings:SellerEmail", "orders@example.com"));
        await TestMails.WriteAsync(app, async mails =>
        {
            Assert.That(mails.IsEnabled, Is.False);
            await mails.AddOrderPaidAsync(TestMails.Order(), default);
            await mails.AddNewOrderToSellerAsync(TestMails.Order(), default);
        });
        await using var scope = app.Services.CreateAsyncScope();
        Assert.That(await scope.ServiceProvider.GetRequiredService<AppDb>().OutboxEmails.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task A_mail_without_a_transaction_is_a_mistake_in_the_program()
    {
        await using var app = new TestApp();
        await using var scope = app.Services.CreateAsyncScope();
        Assert.That(() => scope.ServiceProvider.GetRequiredService<IShopMailService>().AddOrderPaidAsync(TestMails.Order(), default),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task The_host_of_a_request_does_not_get_into_a_mail()
    {
        using var smtp = new SmtpStandIn();
        await using var app = new TestApp(TestMails.SettingsFor(smtp)) { AddServices = TestController.Add };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/test/mail");
        request.Headers.Host = "evil.example.net";
        request.Headers.Add("X-Forwarded-Host", "evil.example.net");
        using var response = await app.CreateClient().SendAsync(request);
        Assert.That(await response.Content.ReadFromJsonAsync<string>(), Is.EqualTo("evil.example.net"), "it got there");
        Assert.That(() => smtp.Mails, Has.Count.EqualTo(1).After(40_000, 100));
        Assert.That(smtp.Mails[0], Does.Contain("https://shop.example.com/orders/").And.Not.Contain("evil"));
    }
}
