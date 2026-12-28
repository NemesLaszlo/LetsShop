using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Validation;

namespace LetsShop.Services.Orders.Models.Addresses.DTOs;

/// <summary>Where an order goes.</summary>
public class PostalAddressDTO
{
    [Required, PlainText, StringLength(Address.NameLength)]
    public required string FirstName { get; init; }

    [Required, PlainText, StringLength(Address.NameLength)]
    public required string LastName { get; init; }

    [Required, PlainText, StringLength(Address.LineLength)]
    public required string Line1 { get; init; }

    [PlainText, StringLength(Address.LineLength)]
    public string? Line2 { get; init; }

    [Required, PlainText, StringLength(Address.CityLength)]
    public required string City { get; init; }

    [PlainText, StringLength(Address.StateLength)]
    public string? State { get; init; }

    [Required, PlainText, StringLength(Address.PostalCodeLength)]
    public required string PostalCode { get; init; }

    /// <summary>A code of two capital letters, such as <c>US</c>. One that the shop ships to.</summary>
    [Required, PlainText, StringLength(Address.CountryLength, MinimumLength = Address.CountryLength)]
    public required string Country { get; init; }
}
