using LetsShop.Common;

namespace LetsShop.Services.App.DTOs;

public class AppInfoDTO
{
    /// <summary>What the application is called.</summary>
    public required string Name { get; init; }

    /// <summary>The address of the logo. Null: the one that the frontend brings.</summary>
    public string? Logo { get; init; }

    /// <summary>Such as <c>2.0.0</c>.</summary>
    public required string Version { get; init; }

    public required ShopInfoDTO Shop { get; init; }

    public required PaymentInfoDTO Payments { get; init; }
}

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

/// <summary>Null where the shop has no such page.</summary>
public class ShopLinksDTO
{
    public string? Contact { get; init; }

    public string? Terms { get; init; }

    public string? Privacy { get; init; }

    public string? Returns { get; init; }
}

public class PaymentInfoDTO
{
    public required PaymentMode Mode { get; init; }

    /// <summary>The key for the payment form. Only with the mode <c>Stripe</c>.</summary>
    public string? PublishableKey { get; init; }

    /// <summary>Whether the keys are test keys, with which no money moves. Only with the mode <c>Stripe</c>.</summary>
    public bool? IsTest { get; init; }
}
