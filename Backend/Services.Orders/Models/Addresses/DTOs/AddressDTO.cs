namespace LetsShop.Services.Orders.Models.Addresses.DTOs;

/// <summary>A saved address.</summary>
public class AddressDTO : SaveAddressDTO
{
    public required Guid Id { get; init; }
}
