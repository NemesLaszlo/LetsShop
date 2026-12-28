namespace LetsShop.Services.Orders.Models.History.DTOs;

/// <summary>Something about an order that a person has to look at. Several can be open at once.</summary>
public class AttentionDTO
{
    /// <summary>The entry in the history.</summary>
    public required Guid Id { get; init; }

    public required string Text { get; init; }

    public required DateTime CreatedAt { get; init; }
}
