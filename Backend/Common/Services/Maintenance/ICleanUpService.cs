namespace LetsShop.Common.Services.Maintenance;

/// <summary>
/// Deletes what a feature does not need any more. Register it with <c>AddScoped&lt;ICleanUpService, ...&gt;()</c>; one job calls all of
/// them. Two servers can do it at the same moment, so it must also be right then.
/// </summary>
public interface ICleanUpService
{
    /// <summary>What it cleans up, for the log: <c>baskets</c>.</summary>
    string Name { get; }

    /// <returns>How many rows were deleted.</returns>
    Task<int> CleanUpAsync(CancellationToken cancelToken);
}
