using LetsShop.Common.Authorization;
using LetsShop.Services.Orders.Models.Addresses.DTOs;
using LetsShop.Services.Orders.Services.Addresses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The saved addresses of the signed-in customer. One of somebody else is not found.</summary>
[ApiController]
[Route("api/addresses")]
[Authorize(nameof(Permission.Public))]
// The address is the same for everybody: a proxy must not give what one customer sees to the next.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AddressesController(IAddressService addresses) : ControllerBase
{
    /// <summary>All of them, the default one first.</summary>
    [HttpGet]
    public Task<IReadOnlyList<AddressDTO>> List(CancellationToken cancelToken) => addresses.ListAsync(User.GetAccountId(), cancelToken);

    /// <summary>Saves a new address.</summary>
    [HttpPost]
    public Task<AddressDTO> Create([FromBody] SaveAddressDTO address, CancellationToken cancelToken) =>
        addresses.CreateAsync(User.GetAccountId(), address, cancelToken);

    /// <summary>Changes an address. Orders that exist keep theirs.</summary>
    [HttpPut("{id:guid}")]
    public Task<AddressDTO> Change(Guid id, [FromBody] SaveAddressDTO address, CancellationToken cancelToken) =>
        addresses.ChangeAsync(User.GetAccountId(), id, address, cancelToken);

    /// <summary>Deletes an address.</summary>
    [HttpDelete("{id:guid}")]
    public Task Delete(Guid id, CancellationToken cancelToken) => addresses.DeleteAsync(User.GetAccountId(), id, cancelToken);
}
