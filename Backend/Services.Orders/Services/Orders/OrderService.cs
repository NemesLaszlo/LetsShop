using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Models.DTOs;
using LetsShop.Common.Services.Payments;
using LetsShop.Services.Catalog;
using LetsShop.Services.Orders.Models.Addresses.DTOs;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Orders.Models.Refunds.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Orders.Services.Orders;

internal sealed class OrderService(IOrdersDbContext db, ICatalogDbContext catalog, IPaymentModeService payments, TimeProvider time) : IOrderService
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
        var productIds = orders.SelectMany(o => o.Items).Select(i => i.ProductId).Distinct().ToArray();
        var pictures = await catalog.Products.Where(p => productIds.Contains(p.Id)).Select(p => new
        {
            p.Id,
            PictureId = p.Pictures.OrderBy(x => x.Position).ThenBy(x => x.Id).Select(x => (Guid?)x.Id).FirstOrDefault()
        }).ToDictionaryAsync(p => p.Id, p => p.PictureId, cancelToken);
        return orders.Select(order => toDto(order, pictures));
    }

    private OrderDTO toDto(Order order, Dictionary<Guid, Guid?> pictures)
    {
        // While a bank works on the payment, the goods stay held however long it takes, and nobody can pay again or cancel.
        var isOpen = order is { Status: OrderStatus.PendingPayment, IsPaymentProcessing: false };
        return new()
        {
            Id = order.Id,
            Number = order.Number,
            CreatedAt = order.CreatedAt,
            Status = order.Status,
            Items =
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
            ],
            Subtotal = order.Subtotal,
            DeliveryPrice = order.DeliveryPrice,
            Total = order.Total,
            RefundedAmount = order.RefundedAmount,
            Email = order.BuyerEmail,
            Address = new PostalAddressDTO
            {
                FirstName = order.ShipFirstName,
                LastName = order.ShipLastName,
                Line1 = order.ShipLine1,
                Line2 = order.ShipLine2,
                City = order.ShipCity,
                State = order.ShipState,
                PostalCode = order.ShipPostalCode,
                Country = order.ShipCountry
            },
            DeliveryMethod = order.DeliveryMethodName,
            DeliveryTime = order.DeliveryTime,
            TrackingNumber = order.TrackingNumber,
            ReservedUntil = isOpen ? order.ReservedUntil : null,
            CanPay = isOpen && order.ReservedUntil > time.GetUtcNow().UtcDateTime && order.FailedPayments < Order.MaxFailedPayments && isOfThisMode(order),
            // An order for real money waits until the shop has its live keys again: only then can it ask whether the order was paid.
            CanCancel = isOpen && (order.IsLive != true || payments.IsLive),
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

    private bool isOfThisMode(Order order) => order.PaymentKind == PaymentKind.Demo
        ? payments.Mode == PaymentMode.Demo
        : payments.Mode == PaymentMode.Stripe && (order.IsLive == null || order.IsLive == payments.IsLive);
}
