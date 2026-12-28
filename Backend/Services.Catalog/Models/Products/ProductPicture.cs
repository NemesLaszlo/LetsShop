using CommonLibraries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Catalog.Models.Products;

/// <summary>A picture of a product. The file store has it in three sizes.</summary>
public class ProductPicture : DbModel<ProductPicture>
{
    public const int FileKeyLength = 255;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid ProductId { get; init; }

    /// <summary>Its place among the pictures of the product. The one with the lowest stands on the list.</summary>
    public required int Position { get; set; }

    /// <summary>The folder of the three sizes in the file store.</summary>
    public required string FileKey { get; init; }

    /// <summary>The size of the largest one in pixels, so that a page can keep the space free.</summary>
    public required int Width { get; init; }

    public required int Height { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<ProductPicture> builder)
    {
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.FileKey).HasMaxLength(FileKeyLength);
        builder.HasOne<Product>().WithMany(p => p.Pictures).HasForeignKey(p => p.ProductId).OnDelete(DeleteBehavior.Cascade);
        // Not unique: while the order changes, two pictures have the same place for a moment.
        builder.HasIndex(p => new { p.ProductId, p.Position });
    }
}
