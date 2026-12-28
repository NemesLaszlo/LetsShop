namespace LetsShop.Services.Orders.Models.Addresses.DTOs;

/// <summary>A new address, or a change of one.</summary>
public class SaveAddressDTO : PostalAddressDTO
{
    /// <summary>The one that the checkout offers first. Another one that was it is then not any more.</summary>
    public required bool IsDefault { get; init; }
}
