using CommonLibraries.AspNetCore.HostedJobs;
using LetsShop.Services.App.Services.Jobs;
using LetsShop.Services.Orders.Services.States;
using LetsShop.Services.Payments.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Payments.Jobs;

/// <summary>Finds what neither the browser nor Stripe tells the shop: that nobody has paid an order in time.</summary>
internal sealed class PaymentUpkeepJob(IOptionsMonitor<PaymentUpkeepJobSettings> settings, IJobRunService jobRuns) : IHostedJob<PaymentUpkeepJobSettings>
{
    public string Name => "PaymentUpkeep";

    public IOptionsMonitor<PaymentUpkeepJobSettings> GetSettings() => settings;

    public Task Run(PaymentUpkeepJobSettings settings, IServiceProvider services, CancellationToken cancelToken) =>
        jobRuns.RunOnceAsync(Name, settings.IntervalSettings, services.GetRequiredService<IExpiredOrderService>().CancelExpiredAsync, cancelToken);
}
