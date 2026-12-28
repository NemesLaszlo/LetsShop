using CommonLibraries;
using LetsShop.Services.Catalog.Models.Products.DTOs;

namespace LetsShop.Services.Catalog.Services.Products;

/// <summary>The products as customers see them: only those that are for sale, and at most a minute old.</summary>
public interface IProductService
{
    Task<PaginationDTO<ProductListItemDTO>> SearchAsync(QueryProductDTO query, CancellationToken cancelToken);

    Task<ProductDTO> GetAsync(Guid id, CancellationToken cancelToken);
}
