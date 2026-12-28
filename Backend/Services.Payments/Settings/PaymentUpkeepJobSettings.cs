using CommonLibraries.AspNetCore.HostedJobs;

namespace LetsShop.Services.Payments.Settings;

/// <summary>When <see cref="Jobs.PaymentUpkeepJob"/> runs. Fixed in the code, so nothing in <c>appsettings.json</c> names it.</summary>
public class PaymentUpkeepJobSettings : HostedJobSettings
{
    public PaymentUpkeepJobSettings()
    {
        Enabled = true;
        IntervalSettings = new() { Interval = TimeSpan.FromMinutes(1) };
    }
}
