namespace LetsShop.Services.Catalog.Models.Names.DTOs;

/// <summary>A brand or a type of product.</summary>
public class CatalogNameDTO
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }
}
