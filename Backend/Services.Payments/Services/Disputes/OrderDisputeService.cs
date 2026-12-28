using LetsShop.Common.Models.DTOs;
using LetsShop.Common.Services.Payments;

namespace LetsShop.Services.Payments.Services.Disputes;

/// <summary>Finds none yet, because nothing reads them from Stripe.</summary>
internal sealed class OrderDisputeService : IOrderDisputeService
{
    public Task<IReadOnlyList<DisputeDTO>> GetDisputesAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancelToken) =>
        Task.FromResult<IReadOnlyList<DisputeDTO>>([]);
}
