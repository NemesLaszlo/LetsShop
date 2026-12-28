using LetsShop.Services.Orders.Models.Addresses;
using LetsShop.Services.Orders.Models.Addresses.DTOs;

namespace LetsShop.Services.Orders.Services.Addresses;

internal static class AddressMapping
{
    /// <summary>Without the spaces around the texts, and with null for an optional one that is empty.</summary>
    public static PostalAddressDTO Tidy(this PostalAddressDTO address) => new()
    {
        FirstName = address.FirstName.Trim(),
        LastName = address.LastName.Trim(),
        Line1 = address.Line1.Trim(),
        Line2 = tidy(address.Line2),
        City = address.City.Trim(),
        State = tidy(address.State),
        PostalCode = address.PostalCode.Trim(),
        Country = address.Country
    };

    public static Address ToAddress(this PostalAddressDTO input, Guid accountId, bool isDefault)
    {
        var tidied = input.Tidy();
        return new()
        {
            AccountId = accountId,
            FirstName = tidied.FirstName,
            LastName = tidied.LastName,
            Line1 = tidied.Line1,
            Line2 = tidied.Line2,
            City = tidied.City,
            State = tidied.State,
            PostalCode = tidied.PostalCode,
            Country = tidied.Country,
            IsDefault = isDefault
        };
    }

    /// <summary>Changes a saved address into another one.</summary>
    public static void Take(this Address address, PostalAddressDTO input)
    {
        var tidied = input.Tidy();
        address.FirstName = tidied.FirstName;
        address.LastName = tidied.LastName;
        address.Line1 = tidied.Line1;
        address.Line2 = tidied.Line2;
        address.City = tidied.City;
        address.State = tidied.State;
        address.PostalCode = tidied.PostalCode;
        address.Country = tidied.Country;
    }

    public static AddressDTO ToDto(this Address address) => new()
    {
        Id = address.Id,
        FirstName = address.FirstName,
        LastName = address.LastName,
        Line1 = address.Line1,
        Line2 = address.Line2,
        City = address.City,
        State = address.State,
        PostalCode = address.PostalCode,
        Country = address.Country,
        IsDefault = address.IsDefault
    };

    private static string? tidy(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
