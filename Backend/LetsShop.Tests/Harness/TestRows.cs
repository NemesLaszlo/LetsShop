using LetsShop.Services.Baskets.Models;
using LetsShop.Services.Catalog.Models.Names;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Refunds;

namespace LetsShop.Tests.Harness;

/// <summary>Rows that the database takes. Two calls give two rows that can stand next to each other.</summary>
public static class TestRows
{
    private static long lastNumber = 500_000;

    /// <summary>In whole seconds, which every engine keeps.</summary>
    public static DateTime Now { get; } = new(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);

    public static Brand Brand(string? nameKey = null) => new() { Name = "Peak", NameKey = nameKey ?? $"{Guid.NewGuid():N}" };

    public static ProductType ProductType(string? nameKey = null) => new() { Name = "Gloves", NameKey = nameKey ?? $"{Guid.NewGuid():N}" };

    /// <summary>Active, for 10.99, with a brand and a type of its own.</summary>
    public static Product Product(int stock = 10)
    {
        var (brand, type) = (Brand(), ProductType());
        return new()
        {
            Name = "Warm Gloves",
            SearchName = "warm gloves",
            Description = "They are warm.",
            Price = 1099,
            Stock = stock,
            IsActive = true,
            BrandId = brand.Id,
            Brand = brand,
            ProductTypeId = type.Id,
            ProductType = type,
            CreatedAt = Now,
            UpdatedAt = Now
        };
    }

    public static DeliveryMethod DeliveryMethod() =>
        new() { Name = "Standard", DeliveryTime = "3 to 5 days", Description = "", Price = 500, IsActive = true, Position = 1 };

    public static Basket Basket(Guid? accountId = null, string? guestKeyHash = null) =>
        new() { AccountId = accountId, GuestKeyHash = guestKeyHash, LastUsedAt = Now };

    /// <summary>Not paid yet, with one line. It is 15.99 when nothing else is said.</summary>
    /// <param name="product">What was ordered. It has to be in the database.</param>
    /// <param name="accountId">Whose it is. Null: the account was deleted.</param>
    /// <param name="number">Its number. Null: one that no other test has.</param>
    /// <param name="checkoutId">The checkout. Null: a new one.</param>
    /// <param name="currency">The currency of the shop when it was placed.</param>
    /// <param name="email">Where its mails go.</param>
    /// <param name="quantity">How many of the product.</param>
    public static Order Order(Product product, Guid? accountId = null, long? number = null, Guid? checkoutId = null, string currency = "usd",
        string email = "ada@example.com", int quantity = 1)
    {
        var order = new Order
        {
            Number = number ?? Interlocked.Increment(ref lastNumber),
            AccountId = accountId,
            BuyerName = "Ada Example",
            BuyerEmail = email,
            SearchEmail = email.ToLowerInvariant(),
            CheckoutId = checkoutId ?? Guid.NewGuid(),
            Currency = currency,
            Subtotal = product.Price * quantity,
            DeliveryPrice = 500,
            Total = product.Price * quantity + 500,
            DeliveryMethodName = "Standard",
            DeliveryTime = "3 to 5 days",
            ShipFirstName = "Ada",
            ShipLastName = "Example",
            ShipLine1 = "1 Main Street",
            ShipCity = "Springfield",
            ShipState = "IL",
            ShipPostalCode = "62701",
            ShipCountry = "US",
            ReservedUntil = Now.AddMinutes(30),
            PaymentKind = PaymentKind.Demo,
            CreatedAt = Now
        };
        order.Items.Add(new()
        {
            OrderId = order.Id,
            ProductId = product.Id,
            ProductName = product.Name,
            BrandName = "Peak",
            TypeName = "Gloves",
            UnitPrice = product.Price,
            Quantity = quantity,
            Position = 1
        });
        return order;
    }

    /// <summary>1.00 of an order that is in the database.</summary>
    public static Refund Refund(Order order) => new()
    {
        Id = Guid.NewGuid(),
        OrderId = order.Id,
        Amount = 100,
        Status = RefundStatus.Pending,
        Source = RefundSource.Admin,
        Reason = "One glove was missing",
        CreatedAt = Now,
        UpdatedAt = Now
    };
}
