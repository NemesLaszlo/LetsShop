using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Catalog.Models.Names;

/// <summary>What kind of product it is, such as gloves.</summary>
public class ProductType : DbModel<ProductType>, ICatalogName
{
    public const int NameLength = 100;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; set; }

    /// <inheritdoc cref="Brand.NameKey"/>
    public required string NameKey { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<ProductType> builder)
    {
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Name).HasMaxLength(NameLength);
        builder.Property(t => t.NameKey).HasMaxLength(64);
        builder.HasIndex(t => t.NameKey).IsUnique();
    }
}
