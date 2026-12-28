namespace LetsShop.Services.Baskets.Models.DTOs;

/// <summary>Why a product in a basket cannot be ordered as it is.</summary>
public enum BasketProblem
{
    /// <summary>Fewer than wanted are left.</summary>
    LessInStock,

    /// <summary>The shop does not sell it any more.</summary>
    Unavailable
}
