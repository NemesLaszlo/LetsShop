using System.Net.Http.Json;
using LetsShop.Services.Baskets.Models.DTOs;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;

namespace LetsShop.Tests.Baskets;

/// <summary>
/// A browser as far as a basket can tell: it keeps the key and sends it along, and somebody may be signed in. The tests see and change
/// the key, which a real browser hides from everybody.
/// </summary>
internal sealed class TestBrowser(TestApp server)
{
    private static readonly HttpClient client = new(new SocketsHttpHandler { UseCookies = false });

    private readonly Uri _address = server.CreateClient().BaseAddress!;
    private Guid? _accountId;

    public string CookieName { get; init; } = "letsshop-basket";

    /// <summary>The value of the cookie. Null: there is none.</summary>
    public string? Key { get; set; }

    /// <summary>The cookie with its rules, as the last answer set it. Null when it set none.</summary>
    public string? LastSetCookie { get; private set; }

    public static TestBrowser SignedIn(TestApp server, Guid accountId, string? key = null)
    {
        var browser = new TestBrowser(server) { Key = key };
        browser.SignIn(accountId);
        return browser;
    }

    public void SignIn(Guid accountId) => _accountId = accountId;

    public Task<BasketDTO> GetAsync() => sendAsync<BasketDTO>(HttpMethod.Get, "/api/basket");

    public Task<BasketDTO> AddAsync(Guid productId, int quantity = 1) =>
        sendAsync<BasketDTO>(HttpMethod.Post, "/api/basket/items", new { productId, quantity });

    public Task<BasketDTO> SetAsync(Guid productId, int quantity) => sendAsync<BasketDTO>(HttpMethod.Put, $"/api/basket/items/{productId}", new { quantity });

    public Task<BasketDTO> RemoveAsync(Guid productId) => sendAsync<BasketDTO>(HttpMethod.Delete, $"/api/basket/items/{productId}");

    public Task<BasketDTO> ClearAsync() => sendAsync<BasketDTO>(HttpMethod.Delete, "/api/basket");

    public async Task<string> TryAddAsync(Guid productId, int quantity = 1) =>
        await outcomeAsync(HttpMethod.Post, "/api/basket/items", new { productId, quantity });

    public async Task<string> TrySetAsync(Guid productId, int quantity) =>
        await outcomeAsync(HttpMethod.Put, $"/api/basket/items/{productId}", new { quantity });

    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        request.RequestUri = new(_address, request.RequestUri!);
        if (_accountId is { } account)
            TestLogin.SignIn(request.Headers, account);
        if (Key != null)
            request.Headers.Add("Cookie", $"{CookieName}={Key}");
        var response = await client.SendAsync(request);
        LastSetCookie = response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies.Single() : null;
        if (LastSetCookie?.StartsWith($"{CookieName}=", StringComparison.Ordinal) == true)
            Key = LastSetCookie[(CookieName.Length + 1)..LastSetCookie.IndexOf(';')] is { Length: > 0 } key ? key : null;
        return response;
    }

    private async Task<T> sendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        using var response = await SendAsync(new(method, path) { Content = body == null ? null : JsonContent.Create(body) });
        return await ApiCalls.ReadAsync<T>(response);
    }

    private async Task<string> outcomeAsync(HttpMethod method, string path, object body)
    {
        using var response = await SendAsync(new(method, path) { Content = JsonContent.Create(body) });
        return await ApiCalls.OutcomeAsync(response);
    }
}
