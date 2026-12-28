using LetsShop.Common.Services.Maintenance;
using LetsShop.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Harness;

/// <summary>Lets a server die at a named point, as far as the database and the other servers can tell, or lets something happen there.</summary>
public sealed class TestCrashPoints : IDisposable
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Lock _oneAtATime = new();
    private string? _next;
    private Func<Task>? _action;

    /// <summary>The request that died. It hangs until <see cref="Dispose"/>, and fails then.</summary>
    public Task Dead { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Sends a request whose server dies at this point, and returns when it is dead. Other requests that come to the point later pass.
    /// </summary>
    /// <param name="point">Where it dies.</param>
    /// <param name="send">Sends the request. It may assert that it succeeds, as the calls of the harness do.</param>
    public async Task DieAtAsync(string point, Func<Task> send)
    {
        (_action, _next) = (null, point);
        // Outside the test, as far as NUnit can tell. The request fails when this object is disposed, which can be before the test is over,
        // and NUnit notes a failed assertion in the test that the code was called from, also when somebody catches the exception.
        using (ExecutionContext.SuppressFlow())
            Dead = Task.Run(send);
        if (await Task.WhenAny(_reached.Task, Dead).WaitAsync(TimeSpan.FromSeconds(30)) != Dead)
            return;
        await Dead;
        Assert.Fail($"The request was over without coming to \"{point}\".");
    }

    /// <summary>The next request that comes to this point does something first, while its transaction is open.</summary>
    public void DoAt(string point, Func<Task> action) => (_action, _next) = (action, point);

    public void Add(IServiceCollection services) =>
        services.AddScoped<ICrashPointService>(s => new CrashPointService(this, s.GetRequiredService<AppDb>()));

    /// <summary>Ends the requests that hang.</summary>
    public void Dispose() => _end.TrySetResult();

    // By value: the names in the attribute of a test are other objects than those in the code.
    private bool takes(string point)
    {
        lock (_oneAtATime)
        {
            if (_next != point)
                return false;
            _next = null;
            return true;
        }
    }

    private sealed class CrashPointService(TestCrashPoints points, AppDb db) : ICrashPointService
    {
        public async Task ReachedAsync(string point)
        {
            if (!points.takes(point))
                return;
            if (points._action is { } action)
            {
                await action();
                return;
            }
            // What a database sees of a dead server: its connection is gone, so the transaction is rolled back and its locks are free.
            await db.Database.GetDbConnection().CloseAsync();
            points._reached.SetResult();
            // An exception here would run the catch blocks, which a dead server does not do.
            await points._end.Task;
            throw new OperationCanceledException($"The test is over. The request died at \"{point}\".");
        }
    }
}
