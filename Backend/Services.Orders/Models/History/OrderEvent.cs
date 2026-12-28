using CommonLibraries;
using LetsShop.Services.Orders.Models.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Orders.Models.History;

/// <summary>An entry in the history of an order. Written in the transaction of the change that it tells about.</summary>
public class OrderEvent : DbModel<OrderEvent>
{
    public const int NoteLength = 500;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid OrderId { get; init; }

    public required OrderEventType Type { get; init; }

    public string? Note { get; init; }

    public required OrderActor Actor { get; init; }

    /// <summary>Which administrator it was. Null for all others, also for customers.</summary>
    public Guid? ActorAccountId { get; init; }

    /// <summary>When an administrator cleared it. Only for <see cref="OrderEventType.AttentionSet"/>.</summary>
    public DateTime? ClosedAt { get; set; }

    public required DateTime CreatedAt { get; init; }

    protected override void OnModelCreating(EntityTypeBuilder<OrderEvent> builder)
    {
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Type).HasMaxLength(40);
        builder.Property(e => e.Note).HasMaxLength(NoteLength);
        builder.Property(e => e.Actor).HasMaxLength(20);
        builder.HasOne<Order>().WithMany(o => o.History).HasForeignKey(e => e.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.OrderId, e.CreatedAt });
    }
}
