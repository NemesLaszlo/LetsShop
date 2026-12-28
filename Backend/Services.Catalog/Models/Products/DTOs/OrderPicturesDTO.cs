namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>The order in which a page shows the pictures of a product.</summary>
public class OrderPicturesDTO
{
    /// <summary>All pictures of the product, the first one for the list at the beginning.</summary>
    public required IReadOnlyList<Guid> PictureIds { get; init; }
}
