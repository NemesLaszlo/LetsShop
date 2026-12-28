using System.Collections.Concurrent;
using CommonLibraries.AspNetCore.Cache;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>A cache that a test can look into, break and slow down. Nothing in it ends by itself.</summary>
public sealed class TestCache : JsonCache
{
    private readonly ConcurrentDictionary<string, string> _values = new();
    private int _calls;

    public bool IsBroken { get; set; }

    /// <summary>How often somebody asked for something or wrote something.</summary>
    public int Calls => _calls;

    public IEnumerable<string> Keys => _values.Keys;

    /// <summary>How long the last value of each key may stay.</summary>
    public ConcurrentDictionary<string, TimeSpan?> Lifetimes { get; } = new();

    /// <summary>Runs before a value is written, with its key.</summary>
    public Func<string, Task> BeforeWrite { get; set; } = _ => Task.CompletedTask;

    public override Task RemoveAsync(string key, CancellationToken cancelToken = default)
    {
        answer();
        _values.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    protected override Task<string?> ReadAsync(string key, CancellationToken cancelToken)
    {
        answer();
        return Task.FromResult(_values.GetValueOrDefault(key));
    }

    protected override async Task WriteAsync(string key, string json, CacheOptions options, CancellationToken cancelToken)
    {
        answer();
        await BeforeWrite(key);
        Lifetimes[key] = options.AbsoluteExpirationRelativeToNow;
        _values[key] = json;
    }

    private void answer()
    {
        Interlocked.Increment(ref _calls);
        if (IsBroken)
            throw new InvalidOperationException("The cache is broken.");
    }
}
