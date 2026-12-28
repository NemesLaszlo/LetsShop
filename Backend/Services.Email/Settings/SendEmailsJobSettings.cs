using CommonLibraries.AspNetCore.HostedJobs;

namespace LetsShop.Services.Email.Settings;

/// <summary>When <see cref="Jobs.SendEmailsJob"/> runs. Fixed in the code, so nothing in <c>appsettings.json</c> names it.</summary>
public class SendEmailsJobSettings : HostedJobSettings
{
    public SendEmailsJobSettings()
    {
        Enabled = true;
        IntervalSettings = new() { Interval = TimeSpan.FromSeconds(10) };
    }
}
