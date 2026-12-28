using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace LetsShop.Tests.Harness;

/// <summary>Calls the API like the pages do.</summary>
public static class ApiCalls
{
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static Task<T> GetAsync<T>(this HttpClient client, string path) => client.CallAsync<T>(HttpMethod.Get, path);

    /// <summary>Sends a request that has to succeed.</summary>
    public static async Task<T> CallAsync<T>(this HttpClient client, HttpMethod method, string path, object? body = null)
    {
        using var response = await client.SendAsync(new(method, path) { Content = contentOf(body) });
        return await ReadAsync<T>(response);
    }

    /// <summary>Reads the answer to a request that has to succeed.</summary>
    public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var request = response.RequestMessage!;
        Assert.That(response.IsSuccessStatusCode,
            $"{request.Method} {request.RequestUri}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>(json))!;
    }

    /// <summary>Sends a request and says how it went.</summary>
    /// <returns><c>200</c>, or the status with the code of the error, such as <c>409 NameTaken</c>.</returns>
    public static async Task<string> TryAsync(this HttpClient client, HttpMethod method, string path, object? body = null)
    {
        using var response = await client.SendAsync(new(method, path) { Content = contentOf(body) });
        return await OutcomeAsync(response);
    }

    /// <inheritdoc cref="TryAsync"/>
    public static async Task<string> OutcomeAsync(HttpResponseMessage response) => response.IsSuccessStatusCode
        ? $"{(int)response.StatusCode}"
        : $"{(int)response.StatusCode} {JsonNode.Parse(await response.Content.ReadAsStringAsync())!["error"]}";

    private static HttpContent? contentOf(object? body) => body as HttpContent ?? (body == null ? null : JsonContent.Create(body, options: json));
}
