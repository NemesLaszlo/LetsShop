using LetsShop.Common.Models.DTOs;

namespace LetsShop.Common.Services.Payments;

/// <summary>Knows the disputes of orders, for the pages that show an order.</summary>
public interface IOrderDisputeService
{
    /// <param name="orderIds">The orders of one page, so that a list asks once and not once for each order.</param>
    /// <param name="cancelToken">Stops the search.</param>
    /// <returns>The disputes of all of them, newest first.</returns>
    Task<IReadOnlyList<DisputeDTO>> GetDisputesAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancelToken);
}
