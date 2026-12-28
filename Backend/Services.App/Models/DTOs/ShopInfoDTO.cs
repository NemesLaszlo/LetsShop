namespace LetsShop.Services.App.Models.DTOs;

public class ShopInfoDTO
{
    /// <summary>The currency of every price, such as <c>usd</c>.</summary>
    public required string Currency { get; init; }

    /// <summary>How many digits of a price stand behind the decimal point. Prices are whole numbers in the smallest unit.</summary>
    public required int CurrencyDigits { get; init; }

    /// <summary>Where the shop ships to: codes such as <c>US</c>.</summary>
    public required IReadOnlyList<string> Countries { get; init; }

    /// <summary>How long an unpaid order holds its goods.</summary>
    public required int ReservationMinutes { get; init; }

    public required ShopLinksDTO Links { get; init; }
}
