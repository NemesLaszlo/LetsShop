using System.Collections.Concurrent;
using LetsShop.Common.Models.DTOs;
using LetsShop.Common.Services.Payments;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Knows the disputes that a test adds.</summary>
public sealed class TestDisputeService : IOrderDisputeService
{
    public ConcurrentBag<DisputeDTO> Disputes { get; } = [];

    public Task<IReadOnlyList<DisputeDTO>> GetDisputesAsync(IReadOnlyCollection<Guid> orderIds, CancellationToken cancelToken) =>
        Task.FromResult<IReadOnlyList<DisputeDTO>>([.. Disputes.Where(d => orderIds.Contains(d.OrderId)).OrderByDescending(d => d.CreatedAt)]);
}
