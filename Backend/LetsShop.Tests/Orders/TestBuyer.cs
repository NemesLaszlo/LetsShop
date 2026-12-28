using LetsShop.Services.Baskets.Models;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Tests.Harness;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Tests.Orders;

/// <summary>A signed-in customer who orders through the API, on either server.</summary>
internal sealed class TestBuyer(OrderShop shop, Guid accountId)
{
    private readonly HttpClient _one = TestShop.SignIn(shop.One, accountId);
    private readonly HttpClient _two = TestShop.SignIn(shop.Two, accountId);

    public Guid AccountId => accountId;

    public HttpClient Client => _one;

    /// <summary>What the checkout page sends.</summary>
    public static object Input(DeliveryMethod delivery, long total, Guid? checkoutId = null, Guid? addressId = null, string country = "US",
        bool save = false) => new
        {
            checkoutId = checkoutId ?? Guid.NewGuid(),
            email = "ada@example.com",
            addressId,
            address = addressId == null ? Address(country) : null,
            saveAddress = save,
            deliveryMethodId = delivery.Id,
            expectedTotal = total
        };

    public static object Address(string country = "US", string line1 = "1 Main Street", bool isDefault = false) => new
    {
        firstName = " Ada",
        lastName = "Example ",
        line1,
        line2 = " ",
        city = "Springfield",
        state = "IL",
        postalCode = "62701",
        country,
        isDefault
    };

    public Task<OrderDTO> OrderAsync(object input, bool onTwo = false) =>
        (onTwo ? _two : _one).CallAsync<OrderDTO>(HttpMethod.Post, "/api/orders", input);

    /// <returns><c>200</c>, or the status with the code of the error.</returns>
    public Task<string> TryOrderAsync(object input, bool onTwo = false) => (onTwo ? _two : _one).TryAsync(HttpMethod.Post, "/api/orders", input);

    public Task<OrderDTO> GetAsync(Guid orderId) => _one.GetAsync<OrderDTO>($"/api/orders/{orderId}");

    public async Task FillBasketAsync(params (Product Product, int Quantity)[] items)
    {
        await using var db = shop.Open();
        var basket = await db.Baskets.SingleOrDefaultAsync(b => b.AccountId == accountId);
        if (basket == null)
            db.Baskets.Add(basket = TestRows.Basket(accountId: accountId));
        foreach (var (index, (product, quantity)) in items.Index())
            db.BasketItems.Add(new BasketItem
            {
                Id = Guid.CreateVersion7(TestRows.Now.AddSeconds(index)), // the order in which they were put in
                BasketId = basket.Id,
                ProductId = product.Id,
                Quantity = quantity
            });
        await db.SaveChangesAsync();
    }

    public async Task<(Guid ProductId, int Quantity)[]> BasketAsync()
    {
        await using var db = shop.Open();
        var basket = db.Baskets.Where(b => b.AccountId == accountId).Select(b => b.Id);
        return [.. (await db.BasketItems.Where(i => basket.Contains(i.BasketId)).ToArrayAsync()).Select(i => (i.ProductId, i.Quantity))];
    }

    public async Task<int> CountOrdersAsync()
    {
        await using var db = shop.Open();
        return await db.Orders.CountAsync(o => o.AccountId == accountId);
    }
}
