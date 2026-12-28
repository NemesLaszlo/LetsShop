using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using LetsShop.Services.Baskets.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace LetsShop.Services.Baskets.Services;

/// <remarks>
/// With HTTPS the name begins with <c>__Host-</c>. Browsers then take the cookie only from this very host. Otherwise a neighbor such as
/// <c>other.example.com</c> could give a visitor the key of a basket that it can read.
/// </remarks>
internal sealed class GuestKeyService(IHttpContextAccessor http, IConfiguration configuration) : IGuestKeyService
{
    private const string Name = "letsshop-basket";
    private const int KeyBytes = 32;

    public string? FindHash() => sentKey is { Length: > 0 } key ? hashOf(key) : null;

    public (string Key, string Hash) Create()
    {
        var key = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(KeyBytes));
        return (key, hashOf(key));
    }

    public void Keep(string? newKey = null)
    {
        var options = createOptions();
        options.MaxAge = Basket.KeptFor;
        context.Response.Cookies.Append(cookieName, newKey ?? sentKey ?? throw new InvalidOperationException("The browser has no key to keep."), options);
    }

    // With the same options: browsers refuse a cookie with __Host- without them, also one that only deletes.
    public void Forget() => context.Response.Cookies.Delete(cookieName, createOptions());

    private HttpContext context => http.HttpContext ?? throw new InvalidOperationException("Only a request has the key of a visitor.");

    // A proxy may speak HTTP to the application, so the address that people use counts, and not the connection.
    private bool isHttps => configuration["HttpSettings:PublicUrl"] is { } url && !string.IsNullOrWhiteSpace(url)
        ? url.TrimStart().StartsWith("https:", StringComparison.OrdinalIgnoreCase)
        : context.Request.IsHttps;

    private string cookieName => isHttps ? $"__Host-{Name}" : Name;

    private string? sentKey => context.Request.Cookies[cookieName];

    // Lax: the browser does not send it with a request that a page of another site makes.
    private CookieOptions createOptions() => new() { HttpOnly = true, Secure = isHttps, SameSite = SameSiteMode.Lax, Path = "/", IsEssential = true };

    // No salt and no slow hash: nobody can try out all values of 32 random bytes.
    private static string hashOf(string key) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
