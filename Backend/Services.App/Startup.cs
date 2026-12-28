using CommonLibraries;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Services.App.Jobs;
using LetsShop.Services.App.Services.Administration;
using LetsShop.Services.App.Services.Health;
using LetsShop.Services.App.Services.Jobs;
using LetsShop.Services.App.Services.Maintenance;
using LetsShop.Services.App.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LetsShop.Services.App;

public static class Startup
{
    /// <summary>Registers the health checks of the database and the cache, the version, the claims of scheduled jobs, the clean-up and the audit.</summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddAppServices<TDb>(this IServiceCollection services) where TDb : IJobRunDbContext
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IJobRunDbContext>(s => s.GetRequiredService<TDb>());
        services.AddSingleton<IJobRunService, JobRunService>();
        services.Common().AddHostedJob<CleanUpJob, CleanUpJobSettings>();
        services.AddScoped<ICrashPointService, CrashPointService>();
        services.AddAdministrationServices();
        services.AddSingleton<Readiness>();
        services.AddHealthChecks()
            .AddReadyCheck<DatabaseHealthCheck>("database")
            .AddOptionalReadyCheck<CacheHealthCheck>("cache");
        return services;
    }
}
