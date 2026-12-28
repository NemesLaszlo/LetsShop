using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Payments.Models.Events;

/// <summary>
/// Something that Stripe reported about one of our orders. Its content is not kept: whoever handles it asks Stripe how things are now, so
/// events can come late, twice or in the wrong order.
/// </summary>
public class StripeEvent : DbModel<StripeEvent>
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>The event at Stripe, <c>evt_...</c>. Unique, so an event that is sent twice is one row.</summary>
    public required string StripeEventId { get; init; }

    /// <summary>Such as <c>payment_intent.succeeded</c>.</summary>
    public required string Type { get; init; }

    /// <summary>What it is about: a payment, a refund or a dispute at Stripe.</summary>
    public required string ObjectId { get; init; }

    public required bool IsLive { get; init; }

    /// <summary>When it happened, by the clock of Stripe.</summary>
    public required DateTime EventCreated { get; init; }

    public required DateTime ReceivedAt { get; init; }

    /// <summary>Null until it was handled.</summary>
    public DateTime? HandledAt { get; set; }

    /// <summary>How many tries failed.</summary>
    public int Attempts { get; set; }

    /// <summary>When a job may try it. A little later than now for a new one, because the request that brought it tries first.</summary>
    public required DateTime NextTryAt { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<StripeEvent> builder)
    {
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.StripeEventId).HasMaxLength(100);
        builder.Property(e => e.Type).HasMaxLength(60);
        builder.Property(e => e.ObjectId).HasMaxLength(100);
        builder.HasIndex(e => e.StripeEventId).IsUnique();
        builder.HasIndex(e => new { e.HandledAt, e.NextTryAt });
        builder.HasIndex(e => e.ReceivedAt);
    }
}
