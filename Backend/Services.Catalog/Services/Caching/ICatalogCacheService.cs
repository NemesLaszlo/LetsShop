namespace LetsShop.Services.Catalog.Services.Caching;

/// <summary>
/// Keeps what every visitor sees for 60 seconds. Not for the pages of administrators, for baskets and for the checkout: they need what the
/// database says now.
/// </summary>
public interface ICatalogCacheService
{
    /// <summary>Takes a value from the cache, or reads it and keeps it. When the cache does not answer, it is read.</summary>
    /// <param name="key">The kind of value and everything that it depends on, such as <c>product:5f0c</c>.</param>
    /// <param name="readAsync">Reads the value from the database.</param>
    /// <param name="cancelToken">Stops it.</param>
    /// <param name="isWorthKeeping">
    /// False for a value that is read each time. Say so for answers to questions that anybody can invent, such as a product that does not
    /// exist: they would push the others out of the cache. Null: every value is kept.
    /// </param>
    Task<T> GetAsync<T>(string key, Func<Task<T>> readAsync, CancellationToken cancelToken, Func<T, bool>? isWorthKeeping = null);

    /// <summary>
    /// Makes everything in the cache old. Call it after the commit of each change by an administrator, never before: another request could
    /// otherwise keep the old value again.
    /// </summary>
    Task ClearAsync();
}
