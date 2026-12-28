namespace LetsShop.Services.Payments.Settings;

/// <summary>The section <c>StripeSettings</c>. Without the two keys the shop takes no payments.</summary>
public class StripeSettings
{
    public const string Section = "StripeSettings";

    /// <summary>The secret key (<c>sk_</c>) or a restricted key (<c>rk_</c>). Default: empty.</summary>
    public string SecretKey { get; set; } = "";

    /// <summary>The publishable key (<c>pk_</c>) of the same mode. Default: empty.</summary>
    public string PublishableKey { get; set; } = "";

    /// <summary>The signing secret of the webhook (<c>whsec_</c>). Required with live keys. Default: empty.</summary>
    public string WebhookSecret { get; set; } = "";

    /// <summary>For tests only: the address of a stand-in for Stripe. Default: empty, Stripe itself.</summary>
    public string ApiUrl { get; set; } = "";
}
