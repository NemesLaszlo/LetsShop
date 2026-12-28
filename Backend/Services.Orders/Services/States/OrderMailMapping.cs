using LetsShop.Common.Services.Mail;
using LetsShop.Services.Orders.Models.Orders;

namespace LetsShop.Services.Orders.Services.States;

internal static class OrderMailMapping
{
    /// <summary>What the mails say about an order. It needs its items.</summary>
    public static OrderMail ToMail(this Order order) => new()
    {
        Id = order.Id,
        Number = order.Number,
        BuyerEmail = order.BuyerEmail,
        Currency = order.Currency,
        Items = [.. order.Items.OrderBy(i => i.Position).Select(i => new OrderMailItem(i.ProductName, i.Quantity, i.UnitPrice * i.Quantity))],
        Subtotal = order.Subtotal,
        DeliveryPrice = order.DeliveryPrice,
        Total = order.Total,
        DeliveryMethod = order.DeliveryMethodName,
        DeliveryTime = order.DeliveryTime,
        ShipTo = envelopeOf(order),
        IsDemo = order.PaymentKind == PaymentKind.Demo
    };

    private static List<string> envelopeOf(Order order)
    {
        var lines = new List<string> { $"{order.ShipFirstName} {order.ShipLastName}", order.ShipLine1 };
        if (order.ShipLine2 != null)
            lines.Add(order.ShipLine2);
        lines.Add(order.ShipState == null ? $"{order.ShipCity} {order.ShipPostalCode}" : $"{order.ShipCity}, {order.ShipState} {order.ShipPostalCode}");
        lines.Add(order.ShipCountry);
        return lines;
    }
}
