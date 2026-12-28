using LetsShop.Common.Services.Mail;
using LetsShop.Common.Settings;
using LetsShop.Services.Email.Models;
using LetsShop.Services.Email.Services.Outbox;
using LetsShop.Services.Email.Services.Shop;
using LetsShop.Services.Email.Services.Texts;
using LetsShop.Tests.Harness;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LetsShop.Tests.Email;

/// <summary>What the mails say.</summary>
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class ShopMailTests
{
    private readonly OrderMail _order = TestMails.Order();
    private readonly List<(EmailMessage Message, Guid? BuyerOf)> _mails = [];

    [Test]
    public async Task A_paid_order_is_there_in_full()
    {
        await service().AddOrderPaidAsync(_order, default);
        Assert.That((_mails[0].Message.To, _mails[0].Message.Subject, _mails[0].BuyerOf), Is.EqualTo(("ada@example.com", "Order 100001 is paid", _order.Id)));
        Assert.That(_mails[0].Message.Text, Is.EqualTo($"""
            Thank you for your order. Its number is 100001, and it is paid. You get another mail when it is on its way.

            2 x Warm Gloves: 21.98 USD
            1 x Hat <"M&M">: 0.00 USD
            Subtotal: 21.98 USD
            Delivery: 5.00 USD
            Total: 26.98 USD

            Delivery:
            Standard, 3 to 5 days

            Address:
            Ada Example
            1 Main Street
            Springfield, IL 62701
            US

            Your order: https://shop.example.com/orders/{_order.Id}

            {"-- "}
            LetsShop
            Returns: https://example.com/returns

            """.ReplaceLineEndings("\n")));
        Assert.That(_mails[0].Message.Html, Does.Contain("Hat &lt;&quot;M&amp;M&quot;&gt;").And.Not.Contain("<\"M"));
        foreach (var part in new[] { "2 x Warm Gloves", "21.98 USD", "26.98 USD", "Standard, 3 to 5 days", "1 Main Street",
            $"<a href=\"https://shop.example.com/orders/{_order.Id}\"", "<a href=\"https://example.com/returns\"" })
            Assert.That(_mails[0].Message.Html, Does.Contain(part));
    }

    [Test]
    public async Task An_order_that_was_not_paid_in_time_says_not_to_pay_any_more()
    {
        await service().AddOrderExpiredAsync(_order, default);
        check("ada@example.com", "Order 100001 was not paid in time", "is canceled", "voucher", "do not pay it any more",
            $"https://shop.example.com/orders/{_order.Id}");
    }

    [TestCase("1Z999", true)]
    [TestCase(null, false)]
    [TestCase(" ", false)]
    public async Task A_shipped_order_has_its_tracking_number_when_there_is_one(string? number, bool isThere)
    {
        await service().AddOrderShippedAsync(_order, number, default);
        check("ada@example.com", "Order 100001 is on its way", "1 Main Street", $"https://shop.example.com/orders/{_order.Id}");
        Assert.That(_mails[0].Message.Text.Contains("Tracking number:\n1Z999\n"), Is.EqualTo(isThere));
        Assert.That(_mails[0].Message.Html!.Contains("Tracking number"), Is.EqualTo(isThere));
    }

    [Test]
    public async Task Money_that_was_paid_back_says_how_much_and_how_long()
    {
        await service().AddMoneyPaidBackAsync(_order, 1050, default);
        check("ada@example.com", "Money back for order 100001", "10.50 USD", "The bank can take 5 to 10 business days",
            $"https://shop.example.com/orders/{_order.Id}");
    }

    [Test]
    public async Task The_seller_hears_about_orders_and_not_about_people()
    {
        await service().AddNewOrderToSellerAsync(_order, default);
        check("orders@example.com", "New order 100001", "26.98 USD", $"https://shop.example.com/admin/orders/{_order.Id}");
        _mails.Clear();
        await service().AddAttentionToSellerAsync(_order.Id, _order.Number, "A refund failed <now>", isDemo: false, default);
        check("orders@example.com", "Order 100001 needs attention", "A refund failed", $"https://shop.example.com/admin/orders/{_order.Id}");
        Assert.That(_mails[0].Message.Html, Does.Contain("&lt;now&gt;"));
    }

    [Test]
    public async Task Without_an_address_the_seller_gets_nothing()
    {
        await service(sellerEmail: "").AddNewOrderToSellerAsync(_order, default);
        await service(sellerEmail: "").AddAttentionToSellerAsync(_order.Id, 1, "A refund failed", isDemo: false, default);
        Assert.That(_mails, Is.Empty);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Every_mail_of_a_demo_order_says_so(bool isDemo)
    {
        var (mails, order) = (service(), _order with { IsDemo = isDemo });
        await mails.AddOrderPaidAsync(order, default);
        await mails.AddOrderExpiredAsync(order, default);
        await mails.AddOrderShippedAsync(order, null, default);
        await mails.AddMoneyPaidBackAsync(order, 1, default);
        await mails.AddNewOrderToSellerAsync(order, default);
        await mails.AddAttentionToSellerAsync(order.Id, order.Number, "A refund failed", isDemo, default);
        Assert.That(_mails, Has.Count.EqualTo(6));
        foreach (var (mail, _) in _mails)
            Assert.That((mail.Text.Contains("no money was charged"), mail.Html!.Contains("no money was charged")), Is.EqualTo((isDemo, isDemo)), mail.Subject);
    }

    [Test]
    public void The_links_at_the_end_are_those_that_are_set()
    {
        var mail = new MailText().Paragraph("Hello").Build("ada@example.com", "Hello", "LetsShop",
            [("Contact", "mailto:shop@example.com"), ("Terms", null), ("Returns", ""), ("Privacy", "https://example.com/privacy?a=1&b=2")]);
        Assert.That(mail.Text, Is.EqualTo("Hello\n\n-- \nLetsShop\nContact: mailto:shop@example.com\nPrivacy: https://example.com/privacy?a=1&b=2\n"));
        Assert.That(mail.Html, Does.Contain("href=\"mailto:shop@example.com\"").And.Contain("href=\"https://example.com/privacy?a=1&amp;b=2\"")
            .And.Not.Contain("Terms").And.Not.Contain("Returns"));
    }

    [TestCase("https://shop.example.com", "https://shop.example.com/orders/1")]
    [TestCase("https://shop.example.com/", "https://shop.example.com/orders/1")]
    [TestCase("https://example.com/shop/", "https://example.com/shop/orders/1")]
    [TestCase("http://Shop.Example.com:8080", "http://shop.example.com:8080/orders/1")]
    [TestCase("https://bücher.example.com", "https://xn--bcher-kva.example.com/orders/1")]
    public void A_link_begins_with_the_public_address(string publicUrl, string link) =>
        Assert.That(new MailLinks(publicUrl).To("/orders/1"), Is.EqualTo(link));

    private void check(string to, string subject, params string[] parts)
    {
        var (mail, buyerOf) = _mails.Single();
        Assert.That((mail.To, mail.Subject, buyerOf), Is.EqualTo((to, subject, to == _order.BuyerEmail ? _order.Id : (Guid?)null)));
        foreach (var part in parts)
        {
            Assert.That(mail.Text, Does.Contain(part));
            Assert.That(mail.Html, Does.Contain(part));
        }
        if (buyerOf == null)
            Assert.That($"{mail.Text}{mail.Html}", Does.Not.Contain("Ada").And.Not.Contain("ada@").And.Not.Contain("Main Street"));
    }

    private ShopMailService service(string sellerEmail = "orders@example.com")
    {
        var settings = new ServiceCollection().Configure<ShopSettings>(s => (s.SellerEmail, s.ReturnsUrl) = (sellerEmail, "https://example.com/returns"))
            .BuildServiceProvider().GetRequiredService<IOptionsMonitor<ShopSettings>>();
        return new(new ListOutbox(_mails), new MailLinks("https://shop.example.com"), settings);
    }

    private sealed class ListOutbox(List<(EmailMessage, Guid?)> mails) : IOutboxService
    {
        public bool IsEnabled => true;

        public Task AddAsync(EmailMessage message, Guid? buyerOf, CancellationToken cancelToken)
        {
            mails.Add((message, buyerOf));
            return Task.CompletedTask;
        }
    }
}
