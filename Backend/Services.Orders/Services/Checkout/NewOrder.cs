using LetsShop.Services.Orders.Models.Addresses.DTOs;
using LetsShop.Services.Orders.Models.Orders.DTOs;

namespace LetsShop.Services.Orders.Services.Checkout;

/// <summary>An order that is about to be placed.</summary>
/// <param name="AccountId">Whose it is.</param>
/// <param name="BuyerName">What the account is called.</param>
/// <param name="Address">Where it goes: a copy of the saved address or the new one.</param>
/// <param name="Input">What the customer sent.</param>
internal sealed record NewOrder(Guid AccountId, string BuyerName, PostalAddressDTO Address, CreateOrderDTO Input);
