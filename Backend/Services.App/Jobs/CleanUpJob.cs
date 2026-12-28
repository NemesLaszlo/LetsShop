using CommonLibraries.AspNetCore.HostedJobs;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Services.App.Services.Jobs;
using LetsShop.Services.App.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.App.Jobs;

/// <summary>Lets every feature delete what it does not need any more.</summary>
internal sealed class CleanUpJob(IOptionsMonitor<CleanUpJobSettings> settings, IJobRunService jobRuns, IServiceScopeFactory scopes, ILogger<CleanUpJob> log)
    : IHostedJob<CleanUpJobSettings>
{
    public string Name => "CleanUp";

    public IOptionsMonitor<CleanUpJobSettings> GetSettings() => settings;

    public Task Run(CleanUpJobSettings settings, IServiceProvider services, CancellationToken cancelToken) =>
        jobRuns.RunOnceAsync(Name, settings.IntervalSettings, _ => cleanUpAsync(services, cancelToken), cancelToken);

    private async Task cleanUpAsync(IServiceProvider services, CancellationToken cancelToken)
    {
        var parts = services.GetServices<ICleanUpService>().Count();
        for (var part = 0; part < parts; part++)
        {
            // A scope for each: rows that one part could not save would otherwise be saved, and fail again, with the next one.
            await using var scope = scopes.CreateAsyncScope();
            var cleanUp = scope.ServiceProvider.GetServices<ICleanUpService>().ElementAt(part);
            try
            {
                var deleted = await cleanUp.CleanUpAsync(cancelToken);
                log.LogInformation("Clean-up of {Part}: {Count} rows deleted", cleanUp.Name, deleted);
            }
            catch (Exception ex) when (!cancelToken.IsCancellationRequested)
            {
                log.LogError(ex, "The clean-up of {Part} failed. What it had to delete stays, and the next run tries again", cleanUp.Name);
            }
        }
    }
}
