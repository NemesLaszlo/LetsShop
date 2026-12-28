using LetsShop.Common.Authorization;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;
using LetsShop.Tests.Harness;

namespace LetsShop.Tests.Orders;

[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class DeliveryMethodTests(InternalDbType type)
{
    private const string AdminPath = "/api/admin/delivery-methods";

    [Test]
    public async Task Administrators_decide_what_the_checkout_offers()
    {
        await using var shop = new OrderShop(type);
        var admin = TestShop.SignIn(shop.One, Guid.NewGuid(), Permission.CatalogAdmin);
        var express = await createAsync("Express", 1500, 2);
        await createAsync(" standard ", 500, 1);
        await createAsync("Pick-up", 0, 1);
        await createAsync("Drone", 9900, 0, isActive: false);

        var offered = await shop.Two.CreateClient().GetAsync<DeliveryMethodDTO[]>("/api/delivery-methods");
        Assert.That(offered.Select(m => (m.Name, m.Price, m.DeliveryTime, m.Description)), Is.EqualTo(new[]
        {
            ("Pick-up", 0L, "2 days", "By truck"), ("standard", 500L, "2 days", "By truck"), ("Express", 1500L, "2 days", "By truck")
        }));
        Assert.That((await admin.GetAsync<AdminDeliveryMethodDTO[]>(AdminPath)).Select(m => (m.Name, m.IsActive, m.Position)),
            Is.EqualTo(new[] { ("Drone", false, 0), ("Pick-up", true, 1), ("standard", true, 1), ("Express", true, 2) }));

        await admin.CallAsync<AdminDeliveryMethodDTO>(HttpMethod.Put, $"{AdminPath}/{express.Id}", input("Express", 1750, 2, false, "By bike"));
        await admin.CallAsync<AdminDeliveryMethodDTO>(HttpMethod.Put, $"{AdminPath}/{express.Id}", input("Express", 1750, 2, false, "By bike"));
        Assert.That(await shop.One.CreateClient().GetAsync<DeliveryMethodDTO[]>("/api/delivery-methods"), Has.Length.EqualTo(2));
        Assert.That(await admin.TryAsync(HttpMethod.Put, $"{AdminPath}/{Guid.NewGuid()}", input("Express", 1, 1, true, "")),
            Is.EqualTo("404 DeliveryMethodNotFound"));

        Assert.That(shop.Audit.Entries.Select(e => (e.Kind, e.Target)), Is.EqualTo(new[]
        {
            (AuditKind.DeliveryMethodCreated, "Express"), (AuditKind.DeliveryMethodCreated, "standard"), (AuditKind.DeliveryMethodCreated, "Pick-up"),
            (AuditKind.DeliveryMethodCreated, "Drone"), (AuditKind.DeliveryMethodChanged, "Express")
        }), "the second time nothing changed");
        Assert.That(shop.Audit.Entries[0].Changes, Is.EqualTo(new AuditedChange[]
        {
            new("Name", null, "Express"), new("Delivery time", null, "2 days"), new("Price", null, "15.00 USD"), new("Position", null, "2"),
            new("Active", null, "True")
        }));
        Assert.That(shop.Audit.Entries[^1].Changes, Is.EqualTo(new AuditedChange[]
        {
            new("Price", "15.00 USD", "17.50 USD"), new("Active", "True", "False"), new("Description", null, null)
        }));

        foreach (var wrong in new[] { input(" ", 1, 1, true, ""), input("Express", -1, 1, true, ""), input("Ex\0press", 1, 1, true, "") })
            Assert.That(await admin.TryAsync(HttpMethod.Post, AdminPath, wrong), Is.EqualTo("400 InvalidInput"));

        Task<AdminDeliveryMethodDTO> createAsync(string name, long price, int position, bool isActive = true) =>
            admin.CallAsync<AdminDeliveryMethodDTO>(HttpMethod.Post, AdminPath, input(name, price, position, isActive, "By truck"));
    }

    private static object input(string name, long price, int position, bool isActive, string description) =>
        new { name, deliveryTime = "2 days", description, price, isActive, position };
}
