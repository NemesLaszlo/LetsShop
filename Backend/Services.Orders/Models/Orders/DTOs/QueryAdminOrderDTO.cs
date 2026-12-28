using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Models.DTOs;
using LetsShop.Common.Validation;

namespace LetsShop.Services.Orders.Models.Orders.DTOs;

/// <summary>Which orders to list for administrators.</summary>
public class QueryAdminOrderDTO : QueryPageDTO
{
    public OrderStatus? Status { get; set; }

    /// <summary>True: only those that somebody has to look at.</summary>
    public bool? Attention { get; set; }

    /// <summary>The number of an order, or a part of the email of its buyer.</summary>
    [StringLength(Order.EmailLength), PlainText]
    public string? Search { get; set; }
}
