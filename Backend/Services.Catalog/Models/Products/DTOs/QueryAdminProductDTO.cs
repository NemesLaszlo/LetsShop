namespace LetsShop.Services.Catalog.Models.Products.DTOs;

/// <summary>Which products to list for administrators.</summary>
public class QueryAdminProductDTO : QueryProductDTO
{
    /// <summary>Only those that customers see, or only the others.</summary>
    public bool? IsActive { get; set; }

    /// <summary>True: only those with 5 or fewer in stock.</summary>
    public bool? LowStock { get; set; }
}
