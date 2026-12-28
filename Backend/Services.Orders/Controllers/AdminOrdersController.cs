using CommonLibraries;
using LetsShop.Common.Authorization;
using LetsShop.Services.Orders.Models.History.DTOs;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Orders.Services.History;
using LetsShop.Services.Orders.Services.Orders;
using LetsShop.Services.Orders.Services.States;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The orders of all customers. What changes an order answers with the order as it is then.</summary>
[ApiController]
[Route("api/admin/orders")]
// Names and addresses of customers do not belong into the cache of a browser that others use too.
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AdminOrdersController(IAdminOrderService orders, IOrderStateService states, IOrderCancelService cancellation, IOrderNoteService notes)
    : ControllerBase
{
    /// <summary>One page of the orders, newest first.</summary>
    [HttpGet]
    [Authorize(nameof(Permission.OrderReader))]
    public Task<PaginationDTO<AdminOrderDTO>> Search([FromQuery] QueryAdminOrderDTO query, CancellationToken cancelToken) =>
        orders.SearchAsync(query, cancelToken);

    /// <summary>One order.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(nameof(Permission.OrderReader))]
    public Task<AdminOrderDTO> Get(Guid id, CancellationToken cancelToken) => orders.GetAsync(id, cancelToken);

    /// <summary>Marks a paid order as shipped, and tells the buyer.</summary>
    [HttpPost("{id:guid}/ship")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public async Task<AdminOrderDTO> Ship(Guid id, [FromBody] ShipOrderDTO shipment, CancellationToken cancelToken)
    {
        await states.ShipAsync(id, shipment.TrackingNumber, User.GetAccountId(), cancelToken);
        return await orders.GetAsync(id, cancelToken);
    }

    /// <summary>Corrects the tracking number of a shipped order, and tells the buyer.</summary>
    [HttpPut("{id:guid}/tracking")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public async Task<AdminOrderDTO> CorrectTracking(Guid id, [FromBody] ShipOrderDTO shipment, CancellationToken cancelToken)
    {
        await states.CorrectTrackingAsync(id, shipment.TrackingNumber, User.GetAccountId(), cancelToken);
        return await orders.GetAsync(id, cancelToken);
    }

    /// <summary>Marks a shipped order as delivered.</summary>
    [HttpPost("{id:guid}/deliver")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public async Task<AdminOrderDTO> Deliver(Guid id, CancellationToken cancelToken)
    {
        await states.DeliverAsync(id, User.GetAccountId(), cancelToken);
        return await orders.GetAsync(id, cancelToken);
    }

    /// <summary>Cancels an order that is not paid yet. A paid one is paid back instead.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public async Task<AdminOrderDTO> Cancel(Guid id, CancellationToken cancelToken)
    {
        await cancellation.CancelAsync(id, User.GetAccountId(), cancelToken);
        return await orders.GetAsync(id, cancelToken);
    }

    /// <summary>Writes a note, and clears what needed attention if asked to.</summary>
    [HttpPost("{id:guid}/notes")]
    [Authorize(nameof(Permission.OrderAdmin))]
    public async Task<AdminOrderDTO> AddNote(Guid id, [FromBody] AddNoteDTO note, CancellationToken cancelToken)
    {
        await notes.AddAsync(id, note, User.GetAccountId(), cancelToken);
        return await orders.GetAsync(id, cancelToken);
    }
}
