using LetsShop.Common.Services.Maintenance;

namespace LetsShop.Services.App.Services.Maintenance;

/// <summary>The application does not stop anywhere. Tests have another one.</summary>
internal sealed class CrashPointService : ICrashPointService
{
    public Task ReachedAsync(string point) => Task.CompletedTask;
}
