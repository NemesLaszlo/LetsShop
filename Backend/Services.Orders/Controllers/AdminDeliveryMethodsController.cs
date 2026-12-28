using LetsShop.Common;
using LetsShop.Common.Authorization;
using LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop.Services.Orders.Controllers;

/// <summary>The ways to ship an order, for administrators.</summary>
[ApiController]
[Route("api/admin/delivery-methods")]
[Authorize(nameof(Permission.CatalogAdmin))]
public class AdminDeliveryMethodsController : ControllerBase
{
    /// <summary>All of them, also those that are switched off.</summary>
    [HttpGet]
    public Task<IReadOnlyList<AdminDeliveryMethodDTO>> List(CancellationToken cancelToken) => throw Errors.NotBuiltYet();

    /// <summary>Adds one.</summary>
    [HttpPost]
    public Task<AdminDeliveryMethodDTO> Create([FromBody] SaveDeliveryMethodDTO method, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();

    /// <summary>Changes one. Orders that exist keep the name and the price they have.</summary>
    [HttpPut("{id:guid}")]
    public Task<AdminDeliveryMethodDTO> Change(Guid id, [FromBody] SaveDeliveryMethodDTO method, CancellationToken cancelToken) =>
        throw Errors.NotBuiltYet();
}
