using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Orders.Models.Counters;

/// <summary>A number that all servers share. The start makes the rows in <see cref="CounterNames"/>.</summary>
public class Counter : DbModel<Counter>
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>One of <see cref="CounterNames"/>.</summary>
    public required string Name { get; init; }

    public required long Value { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<Counter> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Name).HasMaxLength(50);
        builder.HasIndex(c => c.Name).IsUnique();
    }
}
