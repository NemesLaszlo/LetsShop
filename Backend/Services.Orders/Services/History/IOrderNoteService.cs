using LetsShop.Services.Orders.Models.History.DTOs;

namespace LetsShop.Services.Orders.Services.History;

/// <summary>What administrators write about an order. Customers never see it.</summary>
public interface IOrderNoteService
{
    /// <summary>Adds a note to the history of an order, and clears what needed attention if the note says so.</summary>
    Task AddAsync(Guid orderId, AddNoteDTO note, Guid administratorId, CancellationToken cancelToken);
}
