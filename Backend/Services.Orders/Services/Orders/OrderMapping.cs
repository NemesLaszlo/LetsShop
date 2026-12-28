using LetsShop.Services.Catalog;
using LetsShop.Services.Orders.Models.Addresses.DTOs;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders.Services.Orders;

/// <summary>The parts of an order that customers and administrators see in the same way.</summary>
internal static class OrderMapping
{
    /// <summary>The first picture of each product in the orders. One without a picture has null.</summary>
    public static async Task<IReadOnlyDictionary<Guid, Guid?>> FindPicturesAsync(this ICatalogDbContext catalog, IEnumerable<Order> orders,
        CancellationToken cancelToken)
    {
        var productIds = orders.SelectMany(o => o.Items).Select(i => i.ProductId).Distinct().ToArray();
        return await catalog.Products.Where(p => productIds.Contains(p.Id)).Select(p => new
        {
            p.Id,
            PictureId = p.Pictures.OrderBy(x => x.Position).ThenBy(x => x.Id).Select(x => (Guid?)x.Id).FirstOrDefault()
        }).ToDictionaryAsync(p => p.Id, p => p.PictureId, cancelToken);
    }

    public static IReadOnlyList<OrderItemDTO> ToItems(this Order order, IReadOnlyDictionary<Guid, Guid?> pictures) =>
    [
        .. order.Items.OrderBy(i => i.Position).Select(i => new OrderItemDTO
        {
            ProductId = i.ProductId,
            Name = i.ProductName,
            Brand = i.BrandName,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            PictureId = pictures.GetValueOrDefault(i.ProductId)
        })
    ];

    public static PostalAddressDTO ToAddress(this Order order) => new()
    {
        FirstName = order.ShipFirstName,
        LastName = order.ShipLastName,
        Line1 = order.ShipLine1,
        Line2 = order.ShipLine2,
        City = order.ShipCity,
        State = order.ShipState,
        PostalCode = order.ShipPostalCode,
        Country = order.ShipCountry
    };
}
