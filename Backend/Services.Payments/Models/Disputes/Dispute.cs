using CommonLibraries;
using LetsShop.Services.Orders.Models.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Payments.Models.Disputes;

/// <summary>A customer asked their bank to take a payment back. The answer to it is written in the Dashboard of Stripe.</summary>
public class Dispute : DbModel<Dispute>
{
    public const int StatusLength = 40;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid OrderId { get; init; }

    /// <summary>The dispute at Stripe, <c>dp_...</c>.</summary>
    public required string StripeDisputeId { get; init; }

    /// <summary>The word of Stripe, such as <c>needs_response</c>. A text, because Stripe adds new ones.</summary>
    public required string StripeStatus { get; set; }

    /// <summary>In the smallest unit of <see cref="Currency"/>.</summary>
    public required long Amount { get; set; }

    /// <summary>Usually that of the order; some banks dispute in their own.</summary>
    public required string Currency { get; set; }

    /// <summary>The word of Stripe, such as <c>product_not_received</c>.</summary>
    public required string Reason { get; set; }

    /// <summary>The last moment for an answer. Null when none is possible.</summary>
    public DateTime? DueBy { get; set; }

    /// <summary>Whether Stripe still lets the shop pay the money back.</summary>
    public required bool IsChargeRefundable { get; set; }

    /// <summary>Goes up with each change. A server that asked Stripe earlier than another must not write its older answer.</summary>
    public long Version { get; set; }

    public required DateTime CreatedAt { get; init; }

    public required DateTime UpdatedAt { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Dispute> builder)
    {
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.StripeDisputeId).HasMaxLength(100);
        builder.Property(d => d.StripeStatus).HasMaxLength(StatusLength);
        builder.Property(d => d.Currency).HasMaxLength(3);
        builder.Property(d => d.Reason).HasMaxLength(60);
        builder.HasOne<Order>().WithMany().HasForeignKey(d => d.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(d => d.StripeDisputeId).IsUnique();
        builder.HasIndex(d => d.StripeStatus);
    }
}
