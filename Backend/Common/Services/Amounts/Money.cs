using System.Collections.Frozen;

namespace LetsShop.Common.Services.Amounts;

/// <summary>The currencies of the shop. An amount is a whole number in the smallest unit: 1099 is 10.99 USD, and 1099 JPY.</summary>
public static class Money
{
    // Stripe also takes others. Those with three decimals are not here, nor those such as ISK that have no decimals but where
    // Stripe wants two zeros at the end: https://docs.stripe.com/currencies
    private static readonly string[] twoDecimals =
        ["usd", "eur", "gbp", "chf", "cad", "aud", "nzd", "sek", "nok", "dkk", "pln", "czk", "huf", "ron"];

    private static readonly string[] noDecimals = ["jpy"];

    private static readonly FrozenDictionary<string, int> digits =
        twoDecimals.Select(c => (Currency: c, Digits: 2)).Concat(noDecimals.Select(c => (Currency: c, Digits: 0)))
            .ToFrozenDictionary(c => c.Currency, c => c.Digits);

    /// <summary>The codes as Stripe writes them, in lower case.</summary>
    public static IReadOnlyList<string> Currencies { get; } = [.. twoDecimals, .. noDecimals];

    /// <summary>How many digits stand behind the decimal point: 2 for <c>usd</c>, 0 for <c>jpy</c>.</summary>
    /// <exception cref="KeyNotFoundException">The shop does not take this currency. The start checks the one in the settings.</exception>
    public static int DigitsOf(string currency) => digits[currency];
}
