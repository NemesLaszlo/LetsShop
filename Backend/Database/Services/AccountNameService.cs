using System.Collections.Frozen;
using LetsShop.Common.Services.Accounts;

namespace LetsShop.Database.Services;

/// <summary>Knows nobody yet, because the application has no accounts.</summary>
internal sealed class AccountNameService : IAccountNameService
{
    public Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(IEnumerable<Guid> accountIds, CancellationToken cancelToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, string>>(FrozenDictionary<Guid, string>.Empty);
}
