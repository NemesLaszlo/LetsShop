using CommonLibraries;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Services.Email.Jobs;
using LetsShop.Services.Email.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Email.Services.Outbox;

internal static class OutboxRegistration
{
    /// <summary>Registers what takes mails, the job that sends them, and their clean-up.</summary>
    public static IServiceCollection AddOutbox(this IServiceCollection services)
    {
        services.AddScoped<IOutboxService, OutboxService>();
        services.AddScoped<IOutboxSender, OutboxSender>();
        services.AddScoped<ICleanUpService, OutboxCleanUpService>();
        services.Common().AddHostedJob<SendEmailsJob, SendEmailsJobSettings>();
        return services;
    }
}
