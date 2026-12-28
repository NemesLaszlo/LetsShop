using LetsShop.Common.Services.Amounts;
using LetsShop.Common.Services.Mail;
using LetsShop.Common.Settings;
using LetsShop.Services.Email.Services.Outbox;
using LetsShop.Services.Email.Services.Texts;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Email.Services.Shop;

/// <summary>The texts of the mails about orders.</summary>
internal sealed class ShopMailService(IOutboxService outbox, MailLinks links, IOptionsMonitor<ShopSettings> shop) : IShopMailService
{
    public bool IsEnabled => outbox.IsEnabled;

    public Task AddOrderPaidAsync(OrderMail order, CancellationToken cancelToken) =>
        addToBuyerAsync(order, $"Order {order.Number} is paid", new MailText()
            .Paragraph($"Thank you for your order. Its number is {order.Number}, and it is paid. You get another mail when it is on its way.")
            .Amounts(
            [
                .. order.Items.Select(i => ($"{i.Quantity} x {i.Name}", Money.Format(i.LineTotal, order.Currency))),
                ("Subtotal", Money.Format(order.Subtotal, order.Currency)),
                ("Delivery", Money.Format(order.DeliveryPrice, order.Currency)),
                ("Total", Money.Format(order.Total, order.Currency))
            ])
            .Lines("Delivery", [$"{order.DeliveryMethod}, {order.DeliveryTime}"])
            .Lines("Address", order.ShipTo), cancelToken);

    public Task AddOrderExpiredAsync(OrderMail order, CancellationToken cancelToken) =>
        addToBuyerAsync(order, $"Order {order.Number} was not paid in time", new MailText()
            .Paragraph($"Your order {order.Number} over {Money.Format(order.Total, order.Currency)} was not paid in time, so it is canceled.")
            .Paragraph("If you have a voucher or the details of a transfer for this order, do not pay it any more. Money that still arrives is paid back.")
            .Paragraph("If you still want the goods, place a new order."), cancelToken);

    public Task AddOrderShippedAsync(OrderMail order, string? trackingNumber, CancellationToken cancelToken)
    {
        var mail = new MailText().Paragraph($"Your order {order.Number} is on its way to you.");
        if (!string.IsNullOrWhiteSpace(trackingNumber))
            mail.Lines("Tracking number", [trackingNumber]);
        mail.Lines("Delivery", [$"{order.DeliveryMethod}, {order.DeliveryTime}"]).Lines("Address", order.ShipTo);
        return addToBuyerAsync(order, $"Order {order.Number} is on its way", mail, cancelToken);
    }

    public Task AddMoneyPaidBackAsync(OrderMail order, long amount, CancellationToken cancelToken) =>
        addToBuyerAsync(order, $"Money back for order {order.Number}", new MailText()
            .Paragraph($"We paid back {Money.Format(amount, order.Currency)} of your order {order.Number}.")
            .Paragraph("The money goes back the way you paid. The bank can take 5 to 10 business days."), cancelToken);

    public Task AddNewOrderToSellerAsync(OrderMail order, CancellationToken cancelToken) =>
        addToSellerAsync(order.Id, $"New order {order.Number}", order.IsDemo, new MailText()
            .Paragraph($"Order {order.Number} over {Money.Format(order.Total, order.Currency)} is paid and can be shipped."), cancelToken);

    public Task AddAttentionToSellerAsync(Guid orderId, long number, string text, bool isDemo, CancellationToken cancelToken) =>
        addToSellerAsync(orderId, $"Order {number} needs attention", isDemo, new MailText()
            .Paragraph($"Somebody has to look at order {number}:").Paragraph(text), cancelToken);

    private Task addToBuyerAsync(OrderMail order, string subject, MailText mail, CancellationToken cancelToken) =>
        addAsync(order.BuyerEmail, subject, order.IsDemo, mail.Link("Your order", links.To(Links.Order(order.Id))), order.Id, cancelToken);

    // Not as the mail of a buyer: one about attention that cannot be sent would ask for attention again.
    private Task addToSellerAsync(Guid orderId, string subject, bool isDemo, MailText mail, CancellationToken cancelToken) =>
        shop.CurrentValue.SellerEmail is { Length: > 0 } seller
            ? addAsync(seller, subject, isDemo, mail.Link("Open the order", links.To(Links.AdminOrder(orderId))), null, cancelToken)
            : Task.CompletedTask;

    private Task addAsync(string to, string subject, bool isDemo, MailText mail, Guid? buyerOf, CancellationToken cancelToken)
    {
        if (isDemo)
            mail.Paragraph("This is a demo order: no money was charged, and nothing is shipped.");
        return outbox.AddAsync(mail.Build(to, subject, ApplicationInfo.Name,
        [
            ("Contact", ApplicationInfo.ContactUrl), ("Terms", ApplicationInfo.TermsUrl), ("Returns", shop.CurrentValue.ReturnsUrl),
            ("Privacy", ApplicationInfo.PrivacyUrl)
        ]), buyerOf, cancelToken);
    }
}
