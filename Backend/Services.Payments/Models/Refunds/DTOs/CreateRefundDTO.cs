using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Services.Amounts;
using LetsShop.Services.Orders.Models.Refunds;

namespace LetsShop.Services.Payments.Models.Refunds.DTOs;

/// <summary>Pays back an order or a part of it.</summary>
public class CreateRefundDTO
{
    /// <summary>Chosen by the browser. The same one never pays back twice, so the request can be sent again.</summary>
    public required Guid RefundId { get; init; }

    [Range(1, OrderMath.MaxTotal)]
    public required long Amount { get; init; }

    /// <summary>For administrators. Customers do not see it.</summary>
    [Required, StringLength(Refund.ReasonLength)]
    public required string Reason { get; init; }
}
