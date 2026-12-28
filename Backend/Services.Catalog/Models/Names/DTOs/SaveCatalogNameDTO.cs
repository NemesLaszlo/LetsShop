using System.ComponentModel.DataAnnotations;

namespace LetsShop.Services.Catalog.Models.Names.DTOs;

/// <summary>The name of a brand or a type of product.</summary>
public class SaveCatalogNameDTO
{
    [Required, StringLength(Brand.NameLength)]
    public required string Name { get; init; }
}
