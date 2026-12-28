using LetsShop.Services.Orders.Models.Addresses.DTOs;

namespace LetsShop.Services.Orders.Services.Addresses;

/// <summary>The saved addresses of customers. One of somebody else is not found.</summary>
public interface IAddressService
{
    /// <summary>All of an account, the default one first and then the oldest.</summary>
    Task<IReadOnlyList<AddressDTO>> ListAsync(Guid accountId, CancellationToken cancelToken);

    Task<AddressDTO> CreateAsync(Guid accountId, SaveAddressDTO input, CancellationToken cancelToken);

    /// <summary>Changes an address. Orders that exist keep theirs.</summary>
    Task<AddressDTO> ChangeAsync(Guid accountId, Guid id, SaveAddressDTO input, CancellationToken cancelToken);

    Task DeleteAsync(Guid accountId, Guid id, CancellationToken cancelToken);
}
