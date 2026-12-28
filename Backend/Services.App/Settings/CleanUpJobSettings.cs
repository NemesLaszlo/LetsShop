using CommonLibraries.AspNetCore.HostedJobs;

namespace LetsShop.Services.App.Settings;

/// <summary>When <see cref="Jobs.CleanUpJob"/> runs. Fixed in the code, so nothing in <c>appsettings.json</c> names it.</summary>
public class CleanUpJobSettings : HostedJobSettings
{
    public CleanUpJobSettings()
    {
        Enabled = true;
        IntervalSettings = new() { Interval = TimeSpan.FromHours(6) };
    }
}
