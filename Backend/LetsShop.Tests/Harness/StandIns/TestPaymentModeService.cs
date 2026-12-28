using LetsShop.Common.Services.Payments;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Takes payments in the way that a test sets, also in the middle of it.</summary>
public sealed class TestPaymentModeService : IPaymentModeService
{
    public PaymentMode Mode { get; set; } = PaymentMode.Demo;

    public bool IsLive { get; set; }

    public string? PublishableKey => Mode == PaymentMode.Stripe ? "pk_test_fake" : null;
}
