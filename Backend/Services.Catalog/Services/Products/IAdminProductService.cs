using CommonLibraries;
using LetsShop.Services.Catalog.Models.Products.DTOs;

namespace LetsShop.Services.Catalog.Services.Products;

/// <summary>The products for administrators, as they are now.</summary>
public interface IAdminProductService
{
    Task<PaginationDTO<AdminProductDTO>> SearchAsync(QueryAdminProductDTO query, CancellationToken cancelToken);

    Task<AdminProductDTO> GetAsync(Guid id, CancellationToken cancelToken);

    Task<AdminProductDTO> CreateAsync(CreateProductDTO input, CancellationToken cancelToken);

    Task<AdminProductDTO> ChangeAsync(Guid id, ChangeProductDTO input, CancellationToken cancelToken);

    /// <summary>Adds goods or takes some away. Never below zero, whatever orders and other administrators do at the same moment.</summary>
    Task<AdminProductDTO> ChangeStockAsync(Guid id, ChangeStockDTO input, CancellationToken cancelToken);
}
