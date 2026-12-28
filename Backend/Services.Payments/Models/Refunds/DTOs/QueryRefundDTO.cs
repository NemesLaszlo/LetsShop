using LetsShop.Common.Models.DTOs;
using LetsShop.Services.Orders.Models.Refunds;

namespace LetsShop.Services.Payments.Models.Refunds.DTOs;

/// <summary>Which refunds to list.</summary>
public class QueryRefundDTO : QueryPageDTO
{
    public RefundStatus? Status { get; set; }
}
