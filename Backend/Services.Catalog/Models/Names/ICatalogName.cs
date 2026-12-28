namespace LetsShop.Services.Catalog.Models.Names;

/// <summary>What a brand and a type of product have in common.</summary>
public interface ICatalogName
{
    Guid Id { get; }

    string Name { get; set; }

    /// <inheritdoc cref="Brand.NameKey"/>
    string NameKey { get; set; }
}
