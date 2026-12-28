using System.Globalization;
using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Accounts;
using LetsShop.Common.Services.Payments;
using LetsShop.Services.Catalog;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders.Services.Orders;

internal sealed class AdminOrderService(IOrdersDbContext db, ICatalogDbContext catalog, IOrderDisputeService disputes, IAccountNameService names,
    OrderRules rules) : IAdminOrderService
{
    public Task<PaginationDTO<AdminOrderDTO>> SearchAsync(QueryAdminOrderDTO query, CancellationToken cancelToken)
    {
        var orders = db.Orders.AsNoTracking();
        if (query.Status != null)
            orders = orders.Where(o => o.Status == query.Status);
        if (query.Attention == true)
            orders = orders.Where(o => o.Attention != null);
        if (!string.IsNullOrWhiteSpace(query.Search))
            orders = find(orders, query.Search.Trim());

        // The search finds the ids, and the page is read after it. Otherwise the search would run again for each table that belongs to an order.
        return orders.OrderByDescending(o => o.Number).Select(o => o.Id).PerformQuery(query, ids => readAsync(ids, cancelToken), cancelToken);
    }

    public async Task<AdminOrderDTO> GetAsync(Guid orderId, CancellationToken cancelToken)
    {
        var order = (await readAsync([orderId], cancelToken)).SingleOrDefault();
        if (order == null)
            throw Errors.OrderNotFound();
        return order;
    }

    private static IQueryable<Order> find(IQueryable<Order> orders, string search)
    {
        var isNumber = long.TryParse(search.TrimStart('#'), NumberStyles.None, CultureInfo.InvariantCulture, out var number);
        if (isNumber)
            return orders.Where(o => o.Number == number);

        var part = search.ToLowerInvariant();
        return orders.Where(o => o.SearchEmail.Contains(part));
    }

    private async Task<IEnumerable<AdminOrderDTO>> readAsync(Guid[] ids, CancellationToken cancelToken)
    {
        var orders = await db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Refunds).Include(o => o.History).AsSplitQuery()
            .Where(o => ids.Contains(o.Id)).ToArrayAsync(cancelToken);

        // What belongs to all orders of the page is read once.
        var pictures = await catalog.FindPicturesAsync(orders, cancelToken);
        var disputesOf = (await disputes.GetDisputesAsync(ids, cancelToken)).ToLookup(d => d.OrderId);
        var administratorIds = orders.SelectMany(o => o.History).Select(e => e.ActorAccountId)
            .Concat(orders.SelectMany(o => o.Refunds).Select(r => r.CreatedByAccountId)).OfType<Guid>();
        var administrators = await names.GetNamesAsync(administratorIds, cancelToken);

        return orders.OrderByDescending(o => o.Number).Select(order => new AdminOrderDTO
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
            IsDemo = order.PaymentKind == PaymentKind.Demo,
            Buyer = order.BuyerName,
            Refunds = order.ToAdminRefunds(administrators),
            Disputes = [.. disputesOf[order.Id]],
            History = order.ToHistory(administrators),
            IsLive = order.IsLive,
            Refundable = OrderRules.RefundableOf(order),
            OpenAttention = order.ToOpenAttention(),
            PaymentUrl = order.ToPaymentUrl()
        });
    }
}
