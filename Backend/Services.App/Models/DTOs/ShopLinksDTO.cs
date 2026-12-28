namespace LetsShop.Services.App.Models.DTOs;

/// <summary>Null where the shop has no such page.</summary>
public class ShopLinksDTO
{
    public string? Contact { get; init; }

    public string? Terms { get; init; }

    public string? Privacy { get; init; }

    public string? Returns { get; init; }
}
