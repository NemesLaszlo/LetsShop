using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Validation;

namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>Adds goods or takes some away. The new number is never sent, because somebody may buy at the same moment.</summary>
public class ChangeStockDTO
{
    public const int MaxChange = 1_000_000;

    /// <summary>How many more, or fewer when it is below 0.</summary>
    [Range(-MaxChange, MaxChange)]
    public required int Change { get; init; }

    /// <summary>Why, for the audit.</summary>
    [StringLength(200), PlainText]
    public string? Note { get; init; }
}
