using CommonLibraries;
using CommonLibraries.AspNetCore.Cache;
using LetsShop.Common.Services.Maintenance;
using Microsoft.Extensions.Logging;

namespace LetsShop.Services.Catalog.Services.Caching;

/// <summary>
/// The keys hold a generation, which is a random word in the cache itself. A change writes a new one, and nobody finds the old values any
/// more. This also covers a slow request that read the database before the change: it keeps its value under the generation it began with.
/// </summary>
internal sealed class CatalogCacheService(ICache cache, TimeProvider time, ILogger<CatalogCacheService> log) : ICatalogCacheService
{
    private const string GenerationKey = "catalog:generation";

    private const long Never = long.MinValue;

    private static readonly TimeSpan lifetime = TimeSpan.FromSeconds(60);

    // A Redis that is away can take seconds to fail. Without a break, every page would wait for that.
    private static readonly TimeSpan breakAfterFailure = TimeSpan.FromSeconds(10);

    private readonly LogLimit _warning = new(TimeSpan.FromMinutes(1), time);
    private long _failedAt = Never;

    public async Task<T> GetAsync<T>(string key, Func<Task<T>> readAsync, CancellationToken cancelToken, Func<T, bool>? isWorthKeeping = null)
    {
        // Before the database is read. Afterwards, an old value could end up in the new generation.
        if (await tryAsync<string>(async () => await findGenerationAsync(cancelToken), cancelToken) is not { } generation)
            return await readAsync();
        var fullKey = $"catalog:{generation}:{key}";
        if (await tryAsync(() => cache.GetAsync<Entry<T>>(fullKey, cancelToken), cancelToken) is { Value: { } kept })
            return kept;
        var value = await readAsync();
        if (value is not null && isWorthKeeping?.Invoke(value) != false)
            await tryAsync(async () =>
            {
                await cache.SetAsync(fullKey, new Entry<T> { Value = value }, CacheOptions.WithAbsoluteExpirationRelativeToNow(lifetime), cancelToken);
                return "";
            }, cancelToken);
        return value;
    }

    public async Task ClearAsync()
    {
        // Without the token of the request and also during a break: the change is saved, so this has to be tried.
        try
        {
            await startGenerationAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            noteFailure(ex);
        }
    }

    private async Task<string> findGenerationAsync(CancellationToken cancelToken) =>
        await cache.GetArrayAsync<string>(GenerationKey, cancelToken) is [var generation] ? generation : await startGenerationAsync(cancelToken);

    // It has no end, so it stays until the cache needs the room. A lost one is replaced, and the values of the lost one end by themselves.
    private async Task<string> startGenerationAsync(CancellationToken cancelToken)
    {
        var generation = $"{Guid.NewGuid():N}";
        await cache.SetAsync(GenerationKey, [generation], new CacheOptions(), cancelToken);
        return generation;
    }

    /// <returns>Null when the cache does not answer, or did not a moment ago.</returns>
    private async Task<T?> tryAsync<T>(Func<Task<T?>> ask, CancellationToken cancelToken) where T : class
    {
        var failedAt = Interlocked.Read(ref _failedAt);
        if (failedAt != Never && time.GetElapsedTime(failedAt) < breakAfterFailure)
            return null;
        try
        {
            return await ask();
        }
        catch (Exception ex) when (!cancelToken.IsCancellationRequested)
        {
            noteFailure(ex);
            return null;
        }
    }

    private void noteFailure(Exception ex)
    {
        Interlocked.Exchange(ref _failedAt, time.GetTimestamp());
        if (_warning.MayWrite())
            log.LogWarning(ex, "The cache does not answer, so the catalog is read from the database. The shop goes on, but slower, and a change "
                + "of the catalog can take a minute to show. Check the section CacheSettings and the server it names. This message comes at most "
                + "once a minute");
    }

    /// <summary>The cache takes only classes that can be created without values, which the DTOs cannot.</summary>
    internal sealed class Entry<T>
    {
        public T? Value { get; set; }
    }
}
