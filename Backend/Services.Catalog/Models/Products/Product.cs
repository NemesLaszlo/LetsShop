using CommonLibraries;
using LetsShop.Services.Catalog.Models.Names;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Catalog.Models.Products;

/// <summary>Something the shop sells. It is switched off and never deleted, because orders point at it.</summary>
public class Product : DbModel<Product>
{
    public const int NameLength = 100;
    public const int DescriptionLength = 4000;

    /// <summary>With this stock or less, customers learn how many are left, and administrators that there are few.</summary>
    public const int LowStock = 5;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; set; }

    /// <summary>The name in lower case. Search and order use it, because the engines do not agree on capital letters.</summary>
    public required string SearchName { get; set; }

    public required string Description { get; set; }

    /// <summary>In the smallest unit of the currency of the shop.</summary>
    public required long Price { get; set; }

    /// <summary>
    /// How many can still be ordered. Unpaid orders have taken theirs already. Change it with <c>ExecuteUpdateAsync</c> and the needed
    /// stock in the condition, never with a value that was read before.
    /// </summary>
    public required int Stock { get; set; }

    /// <summary>False: customers do not see it and cannot order it.</summary>
    public required bool IsActive { get; set; }

    public required Guid BrandId { get; set; }

    public Brand Brand { get; init; } = null!;

    public required Guid ProductTypeId { get; set; }

    public ProductType ProductType { get; init; } = null!;

    public List<ProductPicture> Pictures { get; } = [];

    public required DateTime CreatedAt { get; init; }

    public required DateTime UpdatedAt { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Products_Price", "[Price] > 0");
            table.HasCheckConstraint("CK_Products_Stock", "[Stock] >= 0");
        });
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Name).HasMaxLength(NameLength);
        builder.Property(p => p.SearchName).HasMaxLength(NameLength);
        builder.Property(p => p.Description).HasMaxLength(DescriptionLength);
        // A brand or a type can only go when no product uses it.
        builder.HasOne(p => p.Brand).WithMany().OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.ProductType).WithMany().OnDelete(DeleteBehavior.Restrict);
        // The list of the customers: active ones, filtered or ordered by one of these.
        builder.HasIndex(p => new { p.IsActive, p.BrandId });
        builder.HasIndex(p => new { p.IsActive, p.ProductTypeId });
        builder.HasIndex(p => new { p.IsActive, p.SearchName });
        builder.HasIndex(p => new { p.IsActive, p.Price });
    }
}
