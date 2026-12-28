namespace LetsShop.Common.Services.Maintenance;

/// <summary>
/// Keeps a message from filling the log when it would come with every request, for example while Redis is away. Each object is for one
/// message, and each server counts for itself.
/// </summary>
/// <param name="wait">How long the message stays away after it was written.</param>
/// <param name="time">The clock.</param>
public sealed class LogLimit(TimeSpan wait, TimeProvider time)
{
    private const long Never = long.MinValue;

    private long _last = Never;

    /// <summary>True for the first caller, and for one again after the wait.</summary>
    public bool MayWrite()
    {
        var last = Interlocked.Read(ref _last);
        return (last == Never || time.GetElapsedTime(last) >= wait) && Interlocked.CompareExchange(ref _last, time.GetTimestamp(), last) == last;
    }
}
