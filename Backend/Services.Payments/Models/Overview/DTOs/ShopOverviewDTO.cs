namespace LetsShop.Services.Payments.Models.Overview.DTOs;

/// <summary>What an administrator sees first.</summary>
public class ShopOverviewDTO
{
    /// <summary>Orders that are paid and not shipped.</summary>
    public required int ToShip { get; init; }

    public required int WaitingForPayment { get; init; }

    /// <summary>Active products with 5 or fewer in stock.</summary>
    public required int LowStock { get; init; }

    /// <summary>Orders that somebody has to look at.</summary>
    public required int NeedAttention { get; init; }

    public required int OpenDisputes { get; init; }

    /// <summary>"Before you can sell": what a new shop still needs.</summary>
    public required IReadOnlyList<SellingRequirementDTO> BeforeSelling { get; init; }
}
