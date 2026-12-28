using System.ComponentModel.DataAnnotations;
using CommonLibraries.Core.Pagination;
using LetsShop.Common.Validation;

namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>Which products to list, and in which order.</summary>
public class QueryProductDTO : SimpleOrderByInputDTO<ProductOrder>, IQueryInput
{
    private const int DefaultCount = 12;

    public Guid? BrandId { get; set; }

    public Guid? TypeId { get; set; }

    /// <summary>A part of the name, 2 to 50 characters.</summary>
    [StringLength(50, MinimumLength = 2), PlainText]
    public string? Search { get; set; }

    /// <summary>The size of a page, from 1 to 48. Default: 12.</summary>
    [Range(1, 48)]
    public int? Count { get; set => field = value ?? DefaultCount; } = DefaultCount; // "?count=" arrives as null, which would mean all

    /// <summary>How many products to skip. Default: 0.</summary>
    [Range(0, int.MaxValue)]
    public int? Offset { get; set; } = 0;
}
