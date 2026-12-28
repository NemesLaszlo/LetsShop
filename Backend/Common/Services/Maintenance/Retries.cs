namespace LetsShop.Common.Services.Maintenance;

/// <summary>How long the shop waits before it tries something again that failed, such as a mail or an event of Stripe.</summary>
public static class Retries
{
    // Soon at first, because most failures are short. Later once an hour, so that a server that is away all night is not asked all the time.
    private static readonly int[] minutes = [1, 2, 4, 8, 16, 32, 60];

    /// <param name="failed">How many tries failed, at least 1.</param>
    /// <returns>1, 2, 4, 8, 16 and 32 minutes, then always 60.</returns>
    public static TimeSpan WaitAfter(int failed) => TimeSpan.FromMinutes(minutes[Math.Clamp(failed, 1, minutes.Length) - 1]);
}
