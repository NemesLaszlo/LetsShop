namespace LetsShop.Common.Services.Accounts;

/// <summary>Knows what accounts are called. Orders keep only the id of an administrator who changed them.</summary>
public interface IAccountNameService
{
    /// <param name="accountIds">The accounts. One can be in it several times.</param>
    /// <param name="cancelToken">Stops the search.</param>
    /// <returns>The names by id. An account that was deleted is not in it.</returns>
    Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(IEnumerable<Guid> accountIds, CancellationToken cancelToken);
}
