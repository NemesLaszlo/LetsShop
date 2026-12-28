using System.ComponentModel.DataAnnotations;
using LetsShop.Common.Models.DTOs;

namespace LetsShop.Services.Payments.Models.Disputes.DTOs;

/// <summary>Which disputes to list.</summary>
public class QueryDisputeDTO : QueryPageDTO
{
    /// <summary>The word of Stripe, such as <c>needs_response</c>.</summary>
    [StringLength(Dispute.StatusLength)]
    public string? Status { get; set; }
}
