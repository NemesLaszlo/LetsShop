using LetsShop.Common.Services.Payments;

namespace LetsShop.Services.App.Models.DTOs;

public class PaymentInfoDTO
{
    public required PaymentMode Mode { get; init; }

    /// <summary>The key for the payment form. Only with the mode <c>Stripe</c>.</summary>
    public string? PublishableKey { get; init; }

    /// <summary>Whether the keys are test keys, with which no money moves. Only with the mode <c>Stripe</c>.</summary>
    public bool? IsTest { get; init; }
}
