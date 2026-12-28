using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Catalog.Models.Products;

/// <summary>
/// A folder in the file store that has to go. The store cannot take part in a transaction, so this row is saved before the files of an
/// upload, and together with the removal of a picture. Whatever fails in between leaves work for the clean-up and no lost files.
/// </summary>
public class PictureCleanUp : DbModel<PictureCleanUp>
{
    /// <summary>How long the clean-up leaves a folder alone, because its upload may still be running.</summary>
    public static readonly TimeSpan KeptFor = TimeSpan.FromHours(1);

    /// <summary>For an upload, the id of its picture.</summary>
    public required Guid Id { get; init; }

    /// <summary>The same as <see cref="ProductPicture.FileKey"/>.</summary>
    public required string Folder { get; init; }

    public required DateTime CreatedAt { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<PictureCleanUp> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Folder).HasMaxLength(ProductPicture.FileKeyLength);
        builder.HasIndex(c => c.CreatedAt);
    }
}
