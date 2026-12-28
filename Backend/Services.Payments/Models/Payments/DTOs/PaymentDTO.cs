namespace LetsShop.Services.Payments.Models.Payments.DTOs;

/// <summary>What the payment form needs.</summary>
public class PaymentDTO
{
    /// <summary>With it, the browser of the buyer pays this order at Stripe. Never store or log it.</summary>
    public required string ClientSecret { get; init; }
}
