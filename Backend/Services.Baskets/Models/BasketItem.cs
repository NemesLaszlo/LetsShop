using CommonLibraries;
using LetsShop.Services.Catalog.Models.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Baskets.Models;

/// <summary>A product in a basket. Its name, price and stock are read from the product each time, so they are never old.</summary>
public class BasketItem : DbModel<BasketItem>
{
    /// <summary>The most of one product in a basket.</summary>
    public const int MaxQuantity = 99;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid BasketId { get; init; }

    public required Guid ProductId { get; init; }

    public Product Product { get; init; } = null!;

    public required int Quantity { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<BasketItem> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_BasketItems_Quantity", "[Quantity] > 0"));
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.HasOne<Basket>().WithMany(b => b.Items).HasForeignKey(i => i.BasketId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(i => i.Product).WithMany().OnDelete(DeleteBehavior.Restrict);
        // Two tabs that add the same product must not make two lines.
        builder.HasIndex(i => new { i.BasketId, i.ProductId }).IsUnique();
    }
}
