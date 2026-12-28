namespace LetsShop.Services.Orders.Services.States;

/// <summary>A payment that has arrived.</summary>
/// <param name="PaymentIntentId">The payment at Stripe. Null for a simulated one.</param>
/// <param name="Amount">What was received, in the smallest unit of the currency.</param>
/// <param name="Currency">Its currency, such as <c>usd</c>.</param>
public sealed record ConfirmedPayment(string? PaymentIntentId, long Amount, string Currency)
{
    public bool IsSimulated => PaymentIntentId == null;
}
