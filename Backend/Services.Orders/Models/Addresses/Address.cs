using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Orders.Models.Addresses;

/// <summary>An address that a customer saved for the next order. Orders have a copy, so a change here changes no order.</summary>
public class Address : DbModel<Address>
{
    /// <summary>For the first and the last name each.</summary>
    public const int NameLength = 100;
    public const int LineLength = 200;
    public const int CityLength = 100;
    public const int StateLength = 100;
    public const int PostalCodeLength = 20;
    public const int CountryLength = 2;

    /// <summary>How many a customer can save.</summary>
    public const int MaxPerAccount = 10;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid AccountId { get; init; }

    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public required string Line1 { get; set; }

    public string? Line2 { get; set; }

    public required string City { get; set; }

    public string? State { get; set; }

    public required string PostalCode { get; set; }

    /// <summary>A code of two capital letters, such as <c>US</c>.</summary>
    public required string Country { get; set; }

    /// <summary>The one that the checkout offers first.</summary>
    public required bool IsDefault { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Address> builder)
    {
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.FirstName).HasMaxLength(NameLength);
        builder.Property(a => a.LastName).HasMaxLength(NameLength);
        builder.Property(a => a.Line1).HasMaxLength(LineLength);
        builder.Property(a => a.Line2).HasMaxLength(LineLength);
        builder.Property(a => a.City).HasMaxLength(CityLength);
        builder.Property(a => a.State).HasMaxLength(StateLength);
        builder.Property(a => a.PostalCode).HasMaxLength(PostalCodeLength);
        builder.Property(a => a.Country).HasMaxLength(CountryLength);
        builder.HasIndex(a => a.AccountId);
    }
}
