namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>A product on its own page.</summary>
public class ProductDTO : ProductListItemDTO
{
    public required string Description { get; init; }

    /// <summary>In the order in which the page shows them.</summary>
    public required IReadOnlyList<Guid> PictureIds { get; init; }

    /// <summary>How many are left. Only when there are 5 or fewer: the rest is nobody's business.</summary>
    public int? Stock { get; init; }
}
