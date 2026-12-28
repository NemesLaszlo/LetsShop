using LetsShop.Services.Orders.Models.History;
using LetsShop.Services.Orders.Models.History.DTOs;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Refunds.DTOs;

namespace LetsShop.Services.Orders.Services.Orders;

/// <summary>The parts of an order that only administrators see.</summary>
internal static class AdminOrderMapping
{
    public static IReadOnlyList<AdminRefundDTO> ToAdminRefunds(this Order order, IReadOnlyDictionary<Guid, string> administrators) =>
    [
        .. order.Refunds.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id).Select(r => new AdminRefundDTO
        {
            Id = r.Id,
            Amount = r.Amount,
            Status = r.Status,
            CreatedAt = r.CreatedAt,
            Source = r.Source,
            Reason = r.Reason,
            Administrator = nameOf(r.CreatedByAccountId, administrators)
        })
    ];

    public static IReadOnlyList<OrderEventDTO> ToHistory(this Order order, IReadOnlyDictionary<Guid, string> administrators) =>
    [
        .. order.History.OrderBy(e => e.CreatedAt).ThenBy(e => e.Id).Select(e => new OrderEventDTO
        {
            Id = e.Id,
            Type = e.Type,
            Note = e.Note,
            Actor = e.Actor,
            Administrator = nameOf(e.ActorAccountId, administrators),
            CreatedAt = e.CreatedAt
        })
    ];

    public static IReadOnlyList<AttentionDTO> ToOpenAttention(this Order order) =>
    [
        .. order.History.Where(e => e.Type == OrderEventType.AttentionSet && e.ClosedAt == null).OrderByDescending(e => e.CreatedAt)
            .Select(e => new AttentionDTO { Id = e.Id, Text = e.Note!, CreatedAt = e.CreatedAt })
    ];

    /// <summary>The payment in the Dashboard of Stripe. Null when there is none.</summary>
    public static string? ToPaymentUrl(this Order order)
    {
        if (order.PaymentIntentId == null)
            return null;
        var mode = order.IsLive == true ? "" : "test/";
        return $"https://dashboard.stripe.com/{mode}payments/{order.PaymentIntentId}";
    }

    private static string? nameOf(Guid? accountId, IReadOnlyDictionary<Guid, string> administrators) =>
        accountId == null ? null : administrators.GetValueOrDefault(accountId.Value);
}
