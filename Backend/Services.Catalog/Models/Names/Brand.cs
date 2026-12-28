using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Catalog.Models.Names;

/// <summary>Who makes a product.</summary>
public class Brand : DbModel<Brand>, ICatalogName
{
    public const int NameLength = 100;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; set; }

    /// <summary>
    /// The name in a form in which "Peak" and "peak " are the same: the SHA-256 of the trimmed name in lower case, in hex. The engines
    /// compare texts in different ways, and this one is the same on all of them.
    /// </summary>
    public required string NameKey { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Brand> builder)
    {
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.Name).HasMaxLength(NameLength);
        builder.Property(b => b.NameKey).HasMaxLength(64);
        builder.HasIndex(b => b.NameKey).IsUnique();
    }
}
