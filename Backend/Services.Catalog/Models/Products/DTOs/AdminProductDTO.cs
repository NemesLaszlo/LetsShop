using LetsShop.Services.Catalog.Models.Names.DTOs;

namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>A product as administrators see it.</summary>
public class AdminProductDTO
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    public required long Price { get; init; }

    /// <summary>How many can still be ordered.</summary>
    public required int Stock { get; init; }

    /// <summary>False: customers do not see it.</summary>
    public required bool IsActive { get; init; }

    public required CatalogNameDTO Brand { get; init; }

    public required CatalogNameDTO Type { get; init; }

    /// <summary>In the order in which the page of the product shows them.</summary>
    public required IReadOnlyList<Guid> PictureIds { get; init; }
}
