using LetsShop.Services.Catalog.Models.Names.DTOs;

namespace LetsShop.Services.Catalog.Services.Names;

/// <summary>What brands and types of products have in common.</summary>
public interface ICatalogNameService
{
    /// <summary>All of them by name, as the shop shows them: at most a minute old.</summary>
    Task<IReadOnlyList<CatalogNameDTO>> ListForShopAsync(CancellationToken cancelToken);

    /// <summary>All of them by name, as they are now.</summary>
    Task<IReadOnlyList<CatalogNameDTO>> ListAsync(CancellationToken cancelToken);

    Task<CatalogNameDTO> CreateAsync(string name, CancellationToken cancelToken);

    Task<CatalogNameDTO> RenameAsync(Guid id, string name, CancellationToken cancelToken);

    /// <summary>Deletes one that no product uses.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancelToken);
}
