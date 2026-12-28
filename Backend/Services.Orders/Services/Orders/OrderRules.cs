using LetsShop.Common.Services.Payments;
using LetsShop.Services.Orders.Models.Orders;

namespace LetsShop.Services.Orders.Services.Orders;

/// <summary>What can be done with an order now.</summary>
internal sealed class OrderRules(IPaymentModeService payments, TimeProvider time)
{
    /// <summary>
    /// The order is unpaid, and nobody works on the payment. While a bank does, the goods stay held however long it takes, and nobody can
    /// pay again or cancel.
    /// </summary>
    public static bool IsOpen(Order order) => order.Status == OrderStatus.PendingPayment && !order.IsPaymentProcessing;

    public bool CanPay(Order order)
    {
        var isInTime = order.ReservedUntil > time.GetUtcNow().UtcDateTime;
        var hasTriesLeft = order.FailedPayments < Order.MaxFailedPayments;
        return IsOpen(order) && isInTime && hasTriesLeft && isOfThisMode(order);
    }

    // An order for real money waits until the shop has its live keys again. Only then can the shop ask whether the order was paid.
    public bool CanCancel(Order order) => IsOpen(order) && (order.IsLive != true || payments.IsLive);

    /// <summary>How much can be paid back now.</summary>
    public static long RefundableOf(Order order)
    {
        var isPaid = order.Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered;
        if (!isPaid || order.RefundsBlocked)
            return 0;
        return order.Total - order.RefundedAmount - order.LostAmount;
    }

    private bool isOfThisMode(Order order)
    {
        if (order.PaymentKind == PaymentKind.Demo)
            return payments.Mode == PaymentMode.Demo;
        return payments.Mode == PaymentMode.Stripe && (order.IsLive == null || order.IsLive == payments.IsLive);
    }
}
