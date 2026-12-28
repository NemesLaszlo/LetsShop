namespace LetsShop.Services.Payments.Models.Overview.DTOs;

/// <summary>What a shop needs before it can sell.</summary>
public enum SellingStep
{
    /// <summary>The keys of Stripe, or the simulated payment.</summary>
    Payments,

    /// <summary>An active product that is in stock.</summary>
    Products,

    /// <summary>An active one.</summary>
    DeliveryMethods,

    /// <summary>A mail server, so that buyers hear about their orders.</summary>
    Mail,

    /// <summary>Contact, terms, privacy and returns.</summary>
    Links
}
