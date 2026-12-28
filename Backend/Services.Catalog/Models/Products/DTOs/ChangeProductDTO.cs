using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Services.Amounts;
using LetsShop.Common.Validation;

namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>Everything about a product except its stock and its pictures, which have requests of their own.</summary>
public class ChangeProductDTO
{
    [Required, StringLength(Product.NameLength), PlainText]
    public required string Name { get; init; }

    [Required, StringLength(Product.DescriptionLength), PlainText(Lines = true)]
    public required string Description { get; init; }

    /// <summary>In the smallest unit of the currency.</summary>
    [Range(1, OrderMath.MaxTotal)]
    public required long Price { get; init; }

    public required Guid BrandId { get; init; }

    public required Guid TypeId { get; init; }

    public required bool IsActive { get; init; }
}
