namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>A product on the list.</summary>
public class ProductListItemDTO
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    /// <summary>In the smallest unit of the currency, like every amount.</summary>
    public required long Price { get; init; }

    /// <summary>The name of the brand.</summary>
    public required string Brand { get; init; }

    /// <summary>The name of the type.</summary>
    public required string Type { get; init; }

    /// <summary>The first picture. Null when there is none.</summary>
    public Guid? PictureId { get; init; }

    public required Availability Availability { get; init; }
}
