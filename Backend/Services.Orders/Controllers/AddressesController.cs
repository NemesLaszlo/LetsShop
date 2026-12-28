using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Orders.Models.Addresses.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The saved addresses of the signed-in customer. One of somebody else is not found.</summary>
[ApiController]
[Route("api/addresses")]
[Authorize(nameof(Permission.Public))]
public class AddressesController : ControllerBase
{
    /// <summary>All of them, the default one first.</summary>
    [HttpGet]
    public Task<IReadOnlyList<AddressDTO>> List(CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Saves a new address.</summary>
    [HttpPost]
    public Task<AddressDTO> Create([FromBody] SaveAddressDTO address, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Changes an address. Orders that exist keep theirs.</summary>
    [HttpPut("{id:guid}")]
    public Task<AddressDTO> Change(Guid id, [FromBody] SaveAddressDTO address, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Deletes an address.</summary>
    [HttpDelete("{id:guid}")]
    public Task Delete(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
