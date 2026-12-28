using System.ComponentModel.DataAnnotations;

namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>A new product.</summary>
public class CreateProductDTO : ChangeProductDTO
{
    /// <summary>How many there are at the beginning.</summary>
    [Range(0, ChangeStockDTO.MaxChange)]
    public required int Stock { get; init; }
}
