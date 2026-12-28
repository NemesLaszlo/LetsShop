namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>What customers learn about the stock.</summary>
public enum Availability
{
    InStock,

    /// <summary>5 or fewer.</summary>
    LowStock,
    SoldOut
}
