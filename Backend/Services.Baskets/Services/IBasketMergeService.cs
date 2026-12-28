namespace LetsShop.Services.Baskets.Services;

/// <summary>Adds the basket that somebody filled before the login to the one of the account.</summary>
public interface IBasketMergeService
{
    /// <summary>
    /// Does it when the browser still has the key of a visitor's basket, and takes the key away. So the first request after a login does
    /// it, and the login itself needs to know nothing about baskets. Several requests at once, also on several servers, add each quantity
    /// once.
    /// </summary>
    Task MergeAsync(Guid accountId, CancellationToken cancelToken);
}
