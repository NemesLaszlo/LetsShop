namespace LetsShop.Services.Orders.Models.History.DTOs;

/// <summary>An entry in the history of an order.</summary>
public class OrderEventDTO
{
    public required Guid Id { get; init; }

    public required OrderEventType Type { get; init; }

    public string? Note { get; init; }

    public required OrderActor Actor { get; init; }

    /// <summary>The name of the administrator. Null for the other actors, and when the account was deleted.</summary>
    public string? Administrator { get; init; }

    public required DateTime CreatedAt { get; init; }
}
