using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Orders.Models.History.DTOs;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The orders of all customers. What changes an order answers with the order as it is then.</summary>
[ApiController]
[Route("api/admin/orders")]
public class AdminOrdersController : ControllerBase
{
    /// <summary>One page of the orders, newest first.</summary>
    [HttpGet]
    [Authorize(nameof(Permission.OrderReader))]
    public Task<PaginationDTO<AdminOrderDTO>> Search([FromQuery] QueryAdminOrderDTO query, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>One order.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(nameof(Permission.OrderReader))]
    public Task<AdminOrderDTO> Get(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Marks a paid order as shipped, and tells the buyer.</summary>
    [HttpPost("{id:guid}/ship")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public Task<AdminOrderDTO> Ship(Guid id, [FromBody] ShipOrderDTO shipment, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Corrects the tracking number of a shipped order, and tells the buyer.</summary>
    [HttpPut("{id:guid}/tracking")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public Task<AdminOrderDTO> CorrectTracking(Guid id, [FromBody] ShipOrderDTO shipment, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Marks a shipped order as delivered.</summary>
    [HttpPost("{id:guid}/deliver")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public Task<AdminOrderDTO> Deliver(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Cancels an order that is not paid yet. A paid one is paid back instead.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public Task<AdminOrderDTO> Cancel(Guid id, CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Writes a note, and clears what needed attention if asked to.</summary>
    [HttpPost("{id:guid}/notes")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public Task<AdminOrderDTO> AddNote(Guid id, [FromBody] AddNoteDTO note, CancellationToken cancelToken) => throw Errors.NotBuiltYet();
}
