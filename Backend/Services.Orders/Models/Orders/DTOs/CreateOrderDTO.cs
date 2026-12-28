using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Validation;
using LetsShop.Services.Orders.Models.Addresses.DTOs;

namespace LetsShop.Services.Orders.Models.Orders.DTOs;

/// <summary>Orders what is in the basket. Prices are not in it: the server knows them.</summary>
public class CreateOrderDTO
{
    /// <summary>Chosen by the browser for this checkout. The same one never gives a second order, so the request can be sent again.</summary>
    public required Guid CheckoutId { get; init; }

    /// <summary>Where the mails about this order go.</summary>
    [Required, EmailAddress, PlainText, StringLength(Order.EmailLength)]
    public required string Email { get; init; }

    /// <summary>A saved address. Null when a new one is in <see cref="Address"/>.</summary>
    public Guid? AddressId { get; init; }

    public PostalAddressDTO? Address { get; init; }

    /// <summary>Keeps the new address for the next order. Without effect when the account has as many as it can have.</summary>
    public bool SaveAddress { get; init; }

    public required Guid DeliveryMethodId { get; init; }

    /// <summary>What the page showed. The server calculates the total itself, and refuses when it is another one.</summary>
    public required long ExpectedTotal { get; init; }
}
