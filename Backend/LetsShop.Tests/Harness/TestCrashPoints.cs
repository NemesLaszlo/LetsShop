using LetsShop.Common.Services.Maintenance;
using LetsShop.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Harness;

/// <summary>Lets a server die at a named point, as far as the database and the other servers can tell.</summary>
public sealed class TestCrashPoints : IDisposable
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private string? _next;

    /// <summary>Ends when a request is dead.</summary>
    public Task Reached => _reached.Task;

    /// <summary>The next request that comes to this point goes no further. Those after it pass.</summary>
    public void DieAt(string point) => _next = point;

    public void Add(IServiceCollection services) =>
        services.AddScoped<ICrashPointService>(s => new CrashPointService(this, s.GetRequiredService<AppDb>()));

    /// <summary>Ends the requests that hang.</summary>
    public void Dispose() => _end.TrySetResult();

    private sealed class CrashPointService(TestCrashPoints points, AppDb db) : ICrashPointService
    {
        public async Task ReachedAsync(string point)
        {
            if (Interlocked.CompareExchange(ref points._next, null, point) != point)
                return;
            // What a database sees of a dead server: its connection is gone, so the transaction is rolled back and its locks are free.
            await db.Database.GetDbConnection().CloseAsync();
            points._reached.SetResult();
            // An exception here would run the catch blocks, which a dead server does not do.
            await points._end.Task;
            throw new OperationCanceledException($"The test is over. The request died at \"{point}\".");
        }
    }
}
