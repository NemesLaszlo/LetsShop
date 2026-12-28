using System.Net;
using System.Net.Http.Headers;
using System.Text;
using LetsShop.Common.Authorization;
using LetsShop.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Api;

/// <summary>Who may call what. A new endpoint needs a line here, so nobody forgets to think about it.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class EndpointTests
{
    private const string AnyId = "0193f000-0000-7000-8000-000000000001";
    private const string Address =
        """ "firstName":"Ada","lastName":"Example","line1":"1 Main Street","city":"Springfield","postalCode":"62701","country":"US" """;
    private const string Product =
        $""" "name":"Gloves","description":"Warm.","price":1099,"brandId":"{AnyId}","typeId":"{AnyId}","isActive":true """;
    private const string DeliveryMethod =
        """{"name":"Standard","deliveryTime":"3 to 5 days","description":"","price":500,"isActive":true,"position":1}""";
    private const string Picture = "a picture";

    // Null: everybody, also without a login.
    private static readonly (string Method, string Path, Permission? Permission, string? Body)[] endpoints =
    [
        ("GET", "/api/app", null, null),
        ("GET", "/api/products", null, null),
        ("GET", "/api/products/{id:guid}", null, null),
        ("GET", "/api/brands", null, null),
        ("GET", "/api/product-types", null, null),
        ("GET", "/api/delivery-methods", null, null),
        ("GET", "/api/pictures/{id:guid}/{size:int}", null, null),
        ("GET", "/api/basket", null, null),
        ("DELETE", "/api/basket", null, null),
        ("POST", "/api/basket/items", null, $$"""{"productId":"{{AnyId}}","quantity":1}"""),
        ("PUT", "/api/basket/items/{productId:guid}", null, """{"quantity":0}"""),
        ("DELETE", "/api/basket/items/{productId:guid}", null, null),
        ("POST", "/api/webhooks/stripe", null, "{}"),
        ("GET", "/api/addresses", Permission.Public, null),
        ("POST", "/api/addresses", Permission.Public, $$"""{{{Address}},"isDefault":true}"""),
        ("PUT", "/api/addresses/{id:guid}", Permission.Public, $$"""{{{Address}},"isDefault":true}"""),
        ("DELETE", "/api/addresses/{id:guid}", Permission.Public, null),
        ("GET", "/api/orders", Permission.Public, null),
        ("GET", "/api/orders/{id:guid}", Permission.Public, null),
        ("POST", "/api/orders", Permission.Public,
            $$"""{"checkoutId":"{{AnyId}}","email":"ada@example.com","addressId":"{{AnyId}}","deliveryMethodId":"{{AnyId}}","expectedTotal":1599}"""),
        ("POST", "/api/orders/{id:guid}/cancel", Permission.Public, null),
        ("POST", "/api/orders/{id:guid}/to-basket", Permission.Public, null),
        ("POST", "/api/orders/{id:guid}/payment", Permission.Public, null),
        ("POST", "/api/orders/{id:guid}/payment/refresh", Permission.Public, null),
        ("POST", "/api/orders/{id:guid}/demo-payment", Permission.Public, """{"outcome":"Succeed"}"""),
        ("GET", "/api/customers/me/export", Permission.Public, null),
        ("GET", "/api/admin/products", Permission.CatalogAdmin, null),
        ("GET", "/api/admin/products/{id:guid}", Permission.CatalogAdmin, null),
        ("POST", "/api/admin/products", Permission.CatalogAdmin, $$"""{{{Product}},"stock":10}"""),
        ("PUT", "/api/admin/products/{id:guid}", Permission.CatalogAdmin, $$"""{{{Product}}}"""),
        ("POST", "/api/admin/products/{id:guid}/stock", Permission.CatalogAdmin, """{"change":-1}"""),
        ("POST", "/api/admin/products/{id:guid}/pictures", Permission.CatalogAdmin, Picture),
        ("PUT", "/api/admin/products/{id:guid}/pictures/order", Permission.CatalogAdmin, """{"pictureIds":[]}"""),
        ("DELETE", "/api/admin/pictures/{id:guid}", Permission.CatalogAdmin, null),
        ("GET", "/api/admin/brands", Permission.CatalogAdmin, null),
        ("POST", "/api/admin/brands", Permission.CatalogAdmin, """{"name":"Peak"}"""),
        ("PUT", "/api/admin/brands/{id:guid}", Permission.CatalogAdmin, """{"name":"Peak"}"""),
        ("DELETE", "/api/admin/brands/{id:guid}", Permission.CatalogAdmin, null),
        ("GET", "/api/admin/product-types", Permission.CatalogAdmin, null),
        ("POST", "/api/admin/product-types", Permission.CatalogAdmin, """{"name":"Gloves"}"""),
        ("PUT", "/api/admin/product-types/{id:guid}", Permission.CatalogAdmin, """{"name":"Gloves"}"""),
        ("DELETE", "/api/admin/product-types/{id:guid}", Permission.CatalogAdmin, null),
        ("GET", "/api/admin/delivery-methods", Permission.CatalogAdmin, null),
        ("POST", "/api/admin/delivery-methods", Permission.CatalogAdmin, DeliveryMethod),
        ("PUT", "/api/admin/delivery-methods/{id:guid}", Permission.CatalogAdmin, DeliveryMethod),
        ("GET", "/api/admin/overview", Permission.OrderReader, null),
        ("GET", "/api/admin/orders", Permission.OrderReader, null),
        ("GET", "/api/admin/orders/{id:guid}", Permission.OrderReader, null),
        ("POST", "/api/admin/orders/{id:guid}/ship", Permission.OrderAdmin, "{}"),
        ("PUT", "/api/admin/orders/{id:guid}/tracking", Permission.OrderAdmin, "{}"),
        ("POST", "/api/admin/orders/{id:guid}/deliver", Permission.OrderAdmin, null),
        ("POST", "/api/admin/orders/{id:guid}/cancel", Permission.OrderAdmin, null),
        ("POST", "/api/admin/orders/{id:guid}/notes", Permission.OrderAdmin, """{"text":"Called the buyer"}"""),
        ("POST", "/api/admin/orders/{id:guid}/sync", Permission.OrderAdmin, null),
        ("POST", "/api/admin/orders/{id:guid}/refunds", Permission.OrderAdmin, $$"""{"refundId":"{{AnyId}}","amount":100,"reason":"One was missing"}"""),
        ("GET", "/api/admin/refunds", Permission.OrderAdmin, null),
        ("GET", "/api/admin/disputes", Permission.OrderAdmin, null)
    ];

    private readonly TestApp _app = new() { AddServices = TestLogin.Add };

    [OneTimeTearDown]
    public ValueTask Stop() => _app.DisposeAsync();

    [Test]
    public void Every_endpoint_has_a_line() =>
        Assert.That(endpoints.Select(e => $"{e.Method} {e.Path}"), Is.EquivalentTo(_app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>().Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() != null)
            .Select(e => $"{e.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods.Single()} /{e.RoutePattern.RawText}")));

    [TestCaseSource(nameof(endpoints))]
    public async Task Only_who_may_call_it_gets_in((string Method, string Path, Permission? Permission, string? Body) endpoint)
    {
        var withoutLogin = await sendAsync(_app.CreateClient());
        if (endpoint.Permission is not { } needed)
        {
            Assert.That(withoutLogin, isIn);
            return;
        }
        Assert.That(withoutLogin, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await sendAsync(TestLogin.SignIn(_app.CreateClient(), Guid.NewGuid(), needed)), isIn, "with the permission itself");
        Assert.That(await sendAsync(TestLogin.SignIn(_app.CreateClient(), Guid.NewGuid(), Permission.SuperAdmin)), isIn, "with all of them");
        if (needed == Permission.Public)
            return;
        // Written out and not read from the tree: a wrong line there would be wrong here too.
        Permission[] above = needed == Permission.OrderReader ? [Permission.OrderAdmin] : [];
        foreach (var holder in above)
            Assert.That(await sendAsync(TestLogin.SignIn(_app.CreateClient(), Guid.NewGuid(), holder)), isIn, $"with {holder}, which includes it");
        var others = Enum.GetValues<Permission>().Except([needed, Permission.SuperAdmin, .. above]).ToArray();
        Assert.That(await sendAsync(TestLogin.SignIn(_app.CreateClient(), Guid.NewGuid(), others)), Is.EqualTo(HttpStatusCode.Forbidden), "with all others");

        async Task<HttpStatusCode> sendAsync(HttpClient client)
        {
            var path = endpoint.Path.Replace("{size:int}", "320").Replace("{id:guid}", AnyId).Replace("{productId:guid}", AnyId);
            using var request = new HttpRequestMessage(new HttpMethod(endpoint.Method), path) { Content = contentOf(endpoint.Body) };
            using var response = await client.SendAsync(request);
            return response.StatusCode;
        }
    }

    [TestCase("/api/basket/items", $$"""{"productId":"{{AnyId}}","quantity":"1"}""", TestName = "A number in quotes is refused")]
    [TestCase("/api/basket/items", $$"""{"productId":"{{AnyId}}"}""", TestName = "A missing number is refused and is not 0")]
    [TestCase($"/api/orders/{AnyId}/demo-payment", """{"outcome":0}""", TestName = "The number of an enum is refused")]
    public async Task A_value_has_one_form(string path, string body)
    {
        var response = await TestLogin.SignIn(_app.CreateClient(), Guid.NewGuid()).PostAsync(path, contentOf(body));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("\"error\":\"InvalidInput\""));
    }

    // The sample ids exist nowhere, so "not found" is a fine answer. "Invalid input" is not: the sample has to reach the action.
    private static NUnit.Framework.Constraints.Constraint isIn =>
        Is.AnyOf(HttpStatusCode.OK, HttpStatusCode.NoContent, HttpStatusCode.NotFound, HttpStatusCode.Conflict, HttpStatusCode.NotImplemented);

    private static HttpContent? contentOf(string? body)
    {
        if (body == null)
            return null;
        if (body != Picture)
            return new StringContent(body, Encoding.UTF8, "application/json");
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent { { file, "picture", "gloves.png" } };
    }
}
