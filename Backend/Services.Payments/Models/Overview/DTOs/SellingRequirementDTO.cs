namespace LetsShop.Services.Payments.Models.Overview.DTOs;

/// <summary>A line of "Before you can sell".</summary>
public class SellingRequirementDTO
{
    public required SellingStep Step { get; init; }

    public required bool Done { get; init; }

    /// <summary>Without it nobody can order. The others are recommended.</summary>
    public required bool Required { get; init; }
}
