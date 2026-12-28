using CommonLibraries;
using LetsShop.Services.Orders.Models.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Orders.Models.Refunds;

/// <summary>Money that goes back to a customer. The row is there before Stripe is asked, so a server that dies in between leaves a trace.</summary>
public class Refund : DbModel<Refund>
{
    public const int ReasonLength = 500;

    /// <summary>
    /// Chosen by the browser, so a request that is sent twice pays back once. For a late payment it is the id of the order, so there can
    /// only be one.
    /// </summary>
    public required Guid Id { get; init; }

    public required Guid OrderId { get; init; }

    /// <summary>The refund at Stripe, <c>re_...</c>. Null until Stripe has answered, and for a simulated payment.</summary>
    public string? StripeRefundId { get; set; }

    /// <summary>In the smallest unit of the currency of the order.</summary>
    public required long Amount { get; init; }

    public required RefundStatus Status { get; set; }

    public required RefundSource Source { get; init; }

    /// <summary>For administrators. Customers do not see it.</summary>
    public required string Reason { get; init; }

    /// <summary>The administrator. Null when nobody made it here.</summary>
    public Guid? CreatedByAccountId { get; init; }

    public required DateTime CreatedAt { get; init; }

    public required DateTime UpdatedAt { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Refund> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_Refunds_Amount", "[Amount] > 0"));
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.StripeRefundId).HasMaxLength(100);
        builder.Property(r => r.Status).HasMaxLength(20);
        builder.Property(r => r.Source).HasMaxLength(20);
        builder.Property(r => r.Reason).HasMaxLength(ReasonLength);
        builder.HasOne<Order>().WithMany(o => o.Refunds).HasForeignKey(r => r.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => r.StripeRefundId).IsUnique();
        builder.HasIndex(r => new { r.Status, r.CreatedAt });
    }
}
