using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Baskets.Models;

/// <summary>The basket of an account or of a visitor.</summary>
public class Basket : DbModel<Basket>
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Whose it is. Null for a visitor. Not a foreign key: this feature does not know the table of the accounts.</summary>
    public Guid? AccountId { get; init; }

    /// <summary>
    /// The SHA-256 of the value in the cookie of a visitor, in hex. Null for an account. The value itself is not here, so nobody who reads
    /// the table can open the basket of somebody else.
    /// </summary>
    public string? GuestKeyHash { get; set; }

    /// <summary>When it was last looked at or changed. Baskets that nobody uses are deleted.</summary>
    public required DateTime LastUsedAt { get; set; }

    public List<BasketItem> Items { get; } = [];

    protected override void OnModelCreating(EntityTypeBuilder<Basket> builder)
    {
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.GuestKeyHash).HasMaxLength(64);
        // One for each account and each cookie. Rows with null do not count, on every engine.
        builder.HasIndex(b => b.AccountId).IsUnique();
        builder.HasIndex(b => b.GuestKeyHash).IsUnique();
        builder.HasIndex(b => b.LastUsedAt);
    }
}
