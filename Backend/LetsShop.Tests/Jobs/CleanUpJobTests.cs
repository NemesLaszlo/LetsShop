using System.Collections.Concurrent;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Database;
using LetsShop.Services.App.Settings;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsShop.Tests.Jobs;

[Parallelizable(ParallelScope.All)]
public sealed class CleanUpJobTests
{
    [Test]
    public async Task A_part_that_fails_stops_no_other_one_and_leaves_nothing_behind()
    {
        var log = new ConcurrentQueue<string>();
        await using var app = new TestApp
        {
            AddServices = services => services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(log))
                .AddScoped<ICleanUpService, Broken>().AddScoped<ICleanUpService, Working>()
        };
        app.CreateClient(); // the first run is at the start
        Assert.That(() => log, Has.Some.EqualTo("Clean-up of working: 3 rows deleted").After(20_000, 50));
        Assert.That(log, Has.One.StartsWith("The clean-up of broken failed."));
        await using var scope = app.Services.CreateAsyncScope();
        var names = await scope.ServiceProvider.GetRequiredService<AppDb>().Counters.Select(c => c.Name).ToListAsync();
        Assert.That(names, Does.Contain("working").And.Not.Contain("broken"));
    }

    [Test]
    public void It_runs_four_times_a_day_without_a_setting()
    {
        var settings = new CleanUpJobSettings();
        Assert.That((settings.Enabled, settings.IntervalSettings.Interval), Is.EqualTo((true, TimeSpan.FromHours(6))));
    }

    private sealed class Broken(AppDb db) : ICleanUpService
    {
        public string Name => "broken";

        public Task<int> CleanUpAsync(CancellationToken cancelToken)
        {
            db.Counters.Add(new() { Name = "broken", Value = 1 });
            throw new IOException("The disk is gone.");
        }
    }

    private sealed class Working(AppDb db) : ICleanUpService
    {
        public string Name => "working";

        public async Task<int> CleanUpAsync(CancellationToken cancelToken)
        {
            db.Counters.Add(new() { Name = "working", Value = 1 });
            await db.SaveChangesAsync(cancelToken);
            return 3;
        }
    }
}
