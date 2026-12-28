using CommonLibraries;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Common.Settings;
using LetsShop.Services.App.Jobs;
using LetsShop.Services.App.Services.Administration;
using LetsShop.Services.App.Services.App;
using LetsShop.Services.App.Services.AppInit;
using LetsShop.Services.App.Services.Health;
using LetsShop.Services.App.Services.Jobs;
using LetsShop.Services.App.Services.Maintenance;
using LetsShop.Services.App.Settings;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LetsShop.Services.App;

public static class StartupExtensions
{
    /// <summary>
    /// Registers what the application knows about itself, what it does at its start, the claims of scheduled jobs, the clean-up, the audit
    /// and the health checks.
    /// </summary>
    /// <typeparam name="TDb">The context of the application.</typeparam>
    public static IServiceCollection AddAppService<TDb>(this IServiceCollection services, DateTime started, InternalDbType databaseType,
        string databaseServer, string databaseName, IWebHostEnvironment env) where TDb : IJobRunDbContext
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IJobRunDbContext>(s => s.GetRequiredService<TDb>());

        // the application itself, and its start
        services.AddSingleton<IAppService>(new AppService(started, databaseType, databaseServer, databaseName, env.ContentRootPath));
        services.AddSingleton<IAppInitService, AppInitService>();

        // scheduled jobs that only one node may do
        services.AddSingleton<IJobRunService, JobRunService>();

        // the job that deletes old rows, and the places where a test lets a server die
        services.Common().AddHostedJob<CleanUpJob, CleanUpJobSettings>();
        services.AddScoped<ICrashPointService, CrashPointService>();

        // the audit of the administrators
        services.AddAdministrationServices();

        // health checks
        services.AddSingleton<Readiness>();
        services.AddHealthChecks()
            .AddReadyCheck<DatabaseHealthCheck>("database")
            .AddOptionalReadyCheck<CacheHealthCheck>("cache");
        return services;
    }
}
