namespace LetsShop.Services.Orders.Services.Checkout;

/// <summary>A product in the basket, with the values that it has at the moment of the order.</summary>
internal sealed record CheckoutLine(Guid BasketItemId, Guid ProductId, int Quantity, string ProductName, string BrandName, string TypeName, long Price,
    bool IsActive);
