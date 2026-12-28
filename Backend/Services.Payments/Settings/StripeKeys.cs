namespace LetsShop.Services.Payments.Settings;

/// <summary>Reads from the beginning of a key what it is for: https://docs.stripe.com/keys.</summary>
internal static class StripeKeys
{
    public static readonly string[] Secret = ["sk_test_", "sk_live_", "rk_test_", "rk_live_"];
    public static readonly string[] Publishable = ["pk_test_", "pk_live_"];
    public static readonly string[] Webhook = ["whsec_"];

    /// <summary>Whether the key begins with one of these and has something behind it, without a space or a line break.</summary>
    public static bool HasForm(string key, string[] beginnings) =>
        beginnings.Any(b => key.StartsWith(b, StringComparison.Ordinal) && key.Length > b.Length) && !key.Any(char.IsWhiteSpace);

    /// <summary>Whether real money moves with this key.</summary>
    public static bool IsLive(string key) => key.Length > 3 && key.AsSpan(3).StartsWith("live_", StringComparison.Ordinal);

    /// <summary>What Stripe calls the mode.</summary>
    public static string ModeOf(bool isLive) => isLive ? "live" : "test";
}
