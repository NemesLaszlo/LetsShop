namespace LetsShop.Services.Payments.Models.Payments.DTOs;

/// <summary>How a simulated payment ends.</summary>
public enum DemoOutcome
{
    Succeed,

    /// <summary>As when a bank declines the card.</summary>
    Decline
}
