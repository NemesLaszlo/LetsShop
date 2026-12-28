namespace LetsShop.Services.App.Models.DTOs;

public class AppInfoDTO
{
    /// <summary>What the application is called.</summary>
    public required string Name { get; init; }

    /// <summary>The address of the logo. Null: the one that the frontend brings.</summary>
    public string? Logo { get; init; }

    /// <summary>Such as <c>2.0.0</c>.</summary>
    public required string Version { get; init; }

    /// <summary>The shop was filled with invented products, and the login page tells the name of a customer to look around with.</summary>
    public required bool Demo { get; init; }

    public required ShopInfoDTO Shop { get; init; }

    public required PaymentInfoDTO Payments { get; init; }

    public required PictureInfoDTO Pictures { get; init; }

    /// <summary>The shop can send mail. Without it, nobody hears about an order by mail.</summary>
    public required bool Mail { get; init; }
}
