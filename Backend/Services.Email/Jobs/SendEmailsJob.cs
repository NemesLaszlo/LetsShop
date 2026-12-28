using CommonLibraries.AspNetCore.HostedJobs;
using LetsShop.Services.Email.Services.Outbox;
using LetsShop.Services.Email.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Email.Jobs;

/// <summary>Sends the mails that wait. Every server does it, because each mail has a claim of its own.</summary>
internal sealed class SendEmailsJob(IOptionsMonitor<SendEmailsJobSettings> settings) : IHostedJob<SendEmailsJobSettings>
{
    public string Name => "SendEmails";

    public IOptionsMonitor<SendEmailsJobSettings> GetSettings() => settings;

    public Task Run(SendEmailsJobSettings settings, IServiceProvider services, CancellationToken cancelToken) =>
        services.GetRequiredService<IOutboxSender>().SendWaitingAsync(cancelToken);
}
