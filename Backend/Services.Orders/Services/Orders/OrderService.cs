using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Models.DTOs;
using LetsShop.Services.Catalog;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Orders.Models.Refunds.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders.Services.Orders;

internal sealed class OrderService(IOrdersDbContext db, ICatalogDbContext catalog, OrderRules rules) : IOrderService
{
    public Task<PaginationDTO<OrderDTO>> ListAsync(Guid accountId, QueryPageDTO page, CancellationToken cancelToken) =>
        ordersOf(accountId).OrderByDescending(o => o.Number).PerformQuery(page, orders => toDtosAsync(orders, cancelToken), cancelToken);

    public async Task<OrderDTO> GetAsync(Guid accountId, Guid orderId, CancellationToken cancelToken)
    {
        var order = await ordersOf(accountId).SingleOrDefaultAsync(o => o.Id == orderId, cancelToken) ?? throw Errors.OrderNotFound();
        return (await toDtosAsync([order], cancelToken)).Single();
    }

    // The account is always in the condition, so no address opens the order of somebody else.
    private IQueryable<Order> ordersOf(Guid accountId) =>
        db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Refunds).AsSplitQuery().Where(o => o.AccountId == accountId);

    private async Task<IEnumerable<OrderDTO>> toDtosAsync(Order[] orders, CancellationToken cancelToken)
    {
        var pictures = await catalog.FindPicturesAsync(orders, cancelToken);
        return orders.Select(order => toDto(order, pictures));
    }

    private OrderDTO toDto(Order order, IReadOnlyDictionary<Guid, Guid?> pictures) => new()
    {
        Id = order.Id,
        Number = order.Number,
        CreatedAt = order.CreatedAt,
        Status = order.Status,
        Items = order.ToItems(pictures),
        Subtotal = order.Subtotal,
        DeliveryPrice = order.DeliveryPrice,
        Total = order.Total,
        RefundedAmount = order.RefundedAmount,
        Email = order.BuyerEmail,
        Address = order.ToAddress(),
        DeliveryMethod = order.DeliveryMethodName,
        DeliveryTime = order.DeliveryTime,
        TrackingNumber = order.TrackingNumber,
        ReservedUntil = OrderRules.IsOpen(order) ? order.ReservedUntil : null,
        CanPay = rules.CanPay(order),
        CanCancel = rules.CanCancel(order),
        PaymentError = order.PaymentError,
        Refunds =
        [
            .. order.Refunds.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id).Select(r => new RefundDTO
            {
                Id = r.Id,
                Amount = r.Amount,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            })
        ],
        IsDemo = order.PaymentKind == PaymentKind.Demo
    };
}
