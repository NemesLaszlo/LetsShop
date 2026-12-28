namespace LetsShop.Services.Baskets.Services;

/// <summary>
/// The key of a visitor's basket. It is a random value in a cookie of the browser, and whoever has it has the basket.
/// </summary>
public interface IGuestKeyService
{
    /// <summary>The hash of the key that the browser sent, as it is in the table. Null when it sent none.</summary>
    string? FindHash();

    /// <summary>Makes a key that nobody can guess. The browser gets it with <see cref="Keep"/>.</summary>
    (string Key, string Hash) Create();

    /// <summary>Lets the browser keep the key for as long as an unused basket is kept, from now on.</summary>
    /// <param name="newKey">Null: the one that it sent.</param>
    void Keep(string? newKey = null);

    /// <summary>Takes the key away from the browser.</summary>
    void Forget();
}
