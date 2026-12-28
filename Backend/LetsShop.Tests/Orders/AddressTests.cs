using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.Addresses.DTOs;
using LetsShop.Tests.Harness;

namespace LetsShop.Tests.Orders;

[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class AddressTests(InternalDbType type)
{
    private const string Path = "/api/addresses";

    private OrderShop _shop = null!;

    [OneTimeSetUp]
    public void Start() => _shop = new(type);

    [OneTimeTearDown]
    public ValueTask Stop() => _shop?.DisposeAsync() ?? default; // null when this engine is left out

    [Test]
    public async Task An_account_has_one_default_address_which_is_first()
    {
        var client = new TestBuyer(_shop, Guid.NewGuid()).Client;
        var first = await saveAsync(client, "1", isDefault: true);
        Assert.That((first.FirstName, first.LastName, first.Line2, first.State, first.IsDefault), Is.EqualTo(("Ada", "Example", (string?)null, "IL", true)));
        await saveAsync(client, "2", isDefault: false);
        var third = await saveAsync(client, "3", isDefault: true);
        Assert.That(await linesAsync(client), Is.EqualTo(new[] { ("3", true), ("1", false), ("2", false) }));

        await client.CallAsync<AddressDTO>(HttpMethod.Put, $"{Path}/{first.Id}", TestBuyer.Address(line1: "1b", isDefault: true));
        Assert.That(await linesAsync(client), Is.EqualTo(new[] { ("1b", true), ("2", false), ("3", false) }));
        Assert.That(await client.TryAsync(HttpMethod.Delete, $"{Path}/{third.Id}"), Is.EqualTo("200"));
        Assert.That(await client.TryAsync(HttpMethod.Delete, $"{Path}/{third.Id}"), Is.EqualTo("404 AddressNotFound"));
        Assert.That(await client.TryAsync(HttpMethod.Put, $"{Path}/{first.Id}", TestBuyer.Address(line1: "1b")), Is.EqualTo("200"));
        Assert.That(await linesAsync(client), Is.EqualTo(new[] { ("1b", false), ("2", false) }), "an account can also have no default one");
    }

    [Test]
    public async Task The_address_of_somebody_else_is_not_found()
    {
        var (owner, stranger) = (new TestBuyer(_shop, Guid.NewGuid()).Client, new TestBuyer(_shop, Guid.NewGuid()).Client);
        var address = await saveAsync(owner, "1", isDefault: true);
        await saveAsync(stranger, "2", isDefault: true);
        Assert.That(await stranger.TryAsync(HttpMethod.Put, $"{Path}/{address.Id}", TestBuyer.Address(isDefault: true)), Is.EqualTo("404 AddressNotFound"));
        Assert.That(await stranger.TryAsync(HttpMethod.Delete, $"{Path}/{address.Id}"), Is.EqualTo("404 AddressNotFound"));
        Assert.That(await linesAsync(owner), Is.EqualTo(new[] { ("1", true) }));
        Assert.That(await linesAsync(stranger), Is.EqualTo(new[] { ("2", true) }));
    }

    [Test]
    public async Task An_address_that_no_order_can_go_to_is_refused()
    {
        var client = new TestBuyer(_shop, Guid.NewGuid()).Client;
        foreach (var country in new[] { "CA", "us" })
            Assert.That(await client.TryAsync(HttpMethod.Post, Path, TestBuyer.Address(country)), Is.EqualTo("409 CountryNotServed"));
        var address = await saveAsync(client, "1", isDefault: false);
        Assert.That(await client.TryAsync(HttpMethod.Put, $"{Path}/{address.Id}", TestBuyer.Address("CA")), Is.EqualTo("409 CountryNotServed"));
        foreach (var line1 in new[] { "", "  ", new string('x', 201), "1 Main\0 Street", "1 Main Street\r\nBcc: x" })
            Assert.That(await client.TryAsync(HttpMethod.Post, Path, TestBuyer.Address(line1: line1)), Is.EqualTo("400 InvalidInput"));
        Assert.That(await linesAsync(client), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task Two_tabs_at_once_save_no_eleventh_address_and_no_second_default_one()
    {
        var account = Guid.NewGuid();
        var (one, two) = (TestShop.SignIn(_shop.One, account), TestShop.SignIn(_shop.Two, account));
        for (var i = 0; i < 8; i += 2)
        {
            await Task.WhenAll(Task.Run(() => saveAsync(one, $"{i}", isDefault: true)), Task.Run(() => saveAsync(two, $"{i + 1}", isDefault: true)));
            Assert.That((await linesAsync(one)).Count(a => a.IsDefault), Is.EqualTo(1));
        }
        await saveAsync(one, "8", isDefault: false);
        var outcomes = await Task.WhenAll(new[] { one, two }.Select(c => Task.Run(() => c.TryAsync(HttpMethod.Post, Path, TestBuyer.Address()))));
        Assert.That(outcomes, Is.EquivalentTo(new[] { "200", "409 AddressLimitReached" }));
        Assert.That(await linesAsync(one), Has.Length.EqualTo(10));
    }

    private static Task<AddressDTO> saveAsync(HttpClient client, string line1, bool isDefault) =>
        client.CallAsync<AddressDTO>(HttpMethod.Post, Path, TestBuyer.Address(line1: line1, isDefault: isDefault));

    private static async Task<(string Line1, bool IsDefault)[]> linesAsync(HttpClient client) =>
        [.. (await client.GetAsync<AddressDTO[]>(Path)).Select(a => (a.Line1, a.IsDefault))];
}
