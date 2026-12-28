using System.Net;
using System.Text;
using LetsShop.Tests.Infrastructure;

namespace LetsShop.Tests.Api;

[Parallelizable(ParallelScope.All)]
public sealed class RateLimitTests
{
    [TestCase("/api/orders", 10)]
    [TestCase("/api/orders/0193f000-0000-7000-8000-000000000001/payment", 30)]
    public async Task An_account_has_a_limit_of_its_own(string path, int requestsPerMinute)
    {
        await using var app = new TestApp { AddServices = TestLogin.Add };
        var (one, other) = (TestLogin.SignIn(app.CreateClient(), Guid.NewGuid()), TestLogin.SignIn(app.CreateClient(), Guid.NewGuid()));
        for (var request = 0; request < requestsPerMinute; request++)
            Assert.That((await postAsync(one, path)).StatusCode, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), $"request {request}");
        var refused = await postAsync(one, path);
        Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(refused.Headers.RetryAfter!.Delta, Is.InRange(TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1)));
        Assert.That(await refused.Content.ReadAsStringAsync(), Does.Contain("\"error\":\"TooManyRequests\""));
        Assert.That((await postAsync(other, path)).StatusCode, Is.Not.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That((await one.GetAsync("/api/orders")).StatusCode, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), "reading has no limit");
    }

    [Test]
    public async Task A_visitor_cannot_fill_the_table_of_the_baskets()
    {
        await using var app = new TestApp();
        // Without cookies, as a script does it. So each one is a new visitor.
        var client = app.CreateClient(new() { HandleCookies = false });
        for (var request = 0; request < 120; request++)
            Assert.That((await postAsync(client, "/api/basket/items")).StatusCode, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), $"request {request}");
        Assert.That((await postAsync(client, "/api/basket/items")).StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That((await client.GetAsync("/api/basket")).StatusCode, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), "looking has no limit");
    }

    private static Task<HttpResponseMessage> postAsync(HttpClient client, string path) =>
        client.PostAsync(path, new StringContent("{}", Encoding.UTF8, "application/json"));
}
