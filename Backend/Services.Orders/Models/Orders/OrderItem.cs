using CommonLibraries;
using LetsShop.Services.Catalog.Models.Names;
using LetsShop.Services.Catalog.Models.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Orders.Models.Orders;

/// <summary>A line of an order: names and price as they were when it was placed.</summary>
public class OrderItem : DbModel<OrderItem>
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid OrderId { get; init; }

    /// <summary>For its picture, for "Order again", and to put the goods back into stock.</summary>
    public required Guid ProductId { get; init; }

    public required string ProductName { get; init; }

    public required string BrandName { get; init; }

    public required string TypeName { get; init; }

    public required long UnitPrice { get; init; }

    public required int Quantity { get; init; }

    /// <summary>Its place in the order.</summary>
    public required int Position { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
            table.HasCheckConstraint("CK_OrderItems_UnitPrice", "[UnitPrice] > 0");
        });
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.ProductName).HasMaxLength(Product.NameLength);
        builder.Property(i => i.BrandName).HasMaxLength(Brand.NameLength);
        builder.Property(i => i.TypeName).HasMaxLength(ProductType.NameLength);
        builder.HasOne<Order>().WithMany(o => o.Items).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
