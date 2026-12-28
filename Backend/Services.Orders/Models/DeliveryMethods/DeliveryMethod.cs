using CommonLibraries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Orders.Models.DeliveryMethods;

/// <summary>A way to ship an order. It is switched off and not deleted, so that an old one can come back.</summary>
public class DeliveryMethod : DbModel<DeliveryMethod>
{
    public const int NameLength = 50;
    public const int DeliveryTimeLength = 50;
    public const int DescriptionLength = 200;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; set; }

    /// <summary>A text for people, such as <c>1 to 2 days</c>.</summary>
    public required string DeliveryTime { get; set; }

    public required string Description { get; set; }

    /// <summary>In the smallest unit of the currency of the shop. 0 is free.</summary>
    public required long Price { get; set; }

    /// <summary>False: the checkout does not offer it.</summary>
    public required bool IsActive { get; set; }

    /// <summary>Its place in the list of the checkout, the lowest first.</summary>
    public required int Position { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<DeliveryMethod> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_DeliveryMethods_Price", "[Price] >= 0"));
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Name).HasMaxLength(NameLength);
        builder.Property(m => m.DeliveryTime).HasMaxLength(DeliveryTimeLength);
        builder.Property(m => m.Description).HasMaxLength(DescriptionLength);
        builder.HasIndex(m => new { m.IsActive, m.Position });
    }
}
