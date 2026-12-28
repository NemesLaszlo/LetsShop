using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using LetsShop.Common.Services.Amounts;

namespace LetsShop.Common.Settings;

/// <summary>
/// The section <c>ShopSettings</c>. Read it through <c>IOptionsMonitor</c> each time a value is needed, and keep none: an administrator
/// will be able to change some of them while the shop runs.
/// </summary>
/// <remarks>The rules are on the properties, so that every way to change a value checks the same ones.</remarks>
public class ShopSettings
{
    public const string Section = "ShopSettings";

    /// <summary>The currency of all prices, one of <see cref="Money.Currencies"/>. Default: <c>usd</c>.</summary>
    [CustomValidation(typeof(ShopSettings), nameof(CheckCurrency))]
    public string Currency { get; set; } = "usd";

    /// <summary>The countries the shop ships to: two-letter codes separated by commas. Default: <c>US</c>.</summary>
    [CustomValidation(typeof(ShopSettings), nameof(CheckCountries))]
    public string Countries { get; set; } = "US";

    /// <summary>How long an unpaid order holds its goods, in minutes from 5 to 120. Default: 30.</summary>
    [Range(5, 120, ErrorMessage = $"{Section}:{nameof(ReservationMinutes)} has to be a number from 5 to 120.")]
    public int ReservationMinutes { get; set; } = 30;

    /// <summary>Who is told about paid orders and about those that need attention. Default: empty, nobody.</summary>
    [CustomValidation(typeof(ShopSettings), nameof(CheckSellerEmail))]
    public string SellerEmail { get; set; } = "";

    /// <summary>The rules for returns, an address with <c>https:</c> or <c>mailto:</c>. Default: empty, no link.</summary>
    [CustomValidation(typeof(ShopSettings), nameof(CheckReturnsUrl))]
    public string ReturnsUrl { get; set; } = "";

    /// <summary>Simulated payments, only without Stripe keys and in the environments Development and Demo. Default: false.</summary>
    public bool DemoPayment { get; set; }

    /// <summary>The codes in <see cref="Countries"/>, in capital letters.</summary>
    public IReadOnlyList<string> GetCountries() => split(Countries);

    /// <param name="country">A code of two capital letters.</param>
    public bool ShipsTo(string country) => GetCountries().Contains(country);

    // The attribute above only finds public methods.
    public static ValidationResult? CheckCurrency(string? currency) => Money.Currencies.Contains(currency)
        ? ValidationResult.Success
        : new($"{Section}:{nameof(Currency)} is \"{currency}\", but it has to be one of {string.Join(", ", Money.Currencies)}.", [nameof(Currency)]);

    public static ValidationResult? CheckCountries(string? countries)
    {
        const string setting = $"{Section}:{nameof(Countries)}";
        if (string.IsNullOrWhiteSpace(countries))
            return new($"{setting} is empty, but the shop has to ship to at least one country, such as US.", [nameof(Countries)]);
        var codes = split(countries);
        if (codes.FirstOrDefault(code => code.Length != 2 || !code.All(char.IsAsciiLetter)) is { } wrong)
            return new($"{setting} has \"{wrong}\", but a country is a code of two letters, and commas stand between them: US,CA.",
                [nameof(Countries)]);
        return codes.GroupBy(code => code).FirstOrDefault(code => code.Count() > 1) is { } twice
            ? new($"{setting} has {twice.Key} more than once.", [nameof(Countries)])
            : ValidationResult.Success;
    }

    public static ValidationResult? CheckSellerEmail(string? email) =>
        string.IsNullOrEmpty(email) || MailAddress.TryCreate(email, out var parsed) && parsed.Address == email
            ? ValidationResult.Success
            : new($"{Section}:{nameof(SellerEmail)} is \"{email}\", which is not an email address.", [nameof(SellerEmail)]);

    // The address becomes a link on the pages, where "javascript:" would run a script.
    public static ValidationResult? CheckReturnsUrl(string? url) =>
        string.IsNullOrEmpty(url) || Uri.TryCreate(url, UriKind.Absolute, out var parsed) && parsed.Host.Length > 0
            && (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeMailto)
            ? ValidationResult.Success
            : new($"{Section}:{nameof(ReturnsUrl)} is \"{url}\", but it has to be an address that starts with https: or mailto:.",
                [nameof(ReturnsUrl)]);

    private static string[] split(string countries) =>
        [.. countries.Split(',', StringSplitOptions.TrimEntries).Select(code => code.ToUpperInvariant())];
}
