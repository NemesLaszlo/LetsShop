using System.Collections.Concurrent;
using LetsShop.Common.Services.Accounts;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Knows the accounts that a test names.</summary>
public sealed class TestAccountNameService : IAccountNameService
{
    public ConcurrentDictionary<Guid, string> Names { get; } = [];

    public Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(IEnumerable<Guid> accountIds, CancellationToken cancelToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, string>>(accountIds.Distinct().Where(Names.ContainsKey).ToDictionary(id => id, id => Names[id]));
}
