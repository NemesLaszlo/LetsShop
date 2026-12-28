using System.Globalization;
using CommonLibraries;
using CommonLibraries.Core.Pagination;
using LetsShop.Common;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.Catalog.Services.Caching;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Catalog.Services.Products;

internal sealed class ProductService(ICatalogDbContext db, ICatalogCacheService cache) : IProductService
{
    private IQueryable<Product> forSale => db.Products.AsNoTracking().Where(p => p.IsActive);

    public Task<PaginationDTO<ProductListItemDTO>> SearchAsync(QueryProductDTO query, CancellationToken cancelToken)
    {
        // Hardly anybody searches for the same, and everybody can invent searches until the cache is full.
        if (query.Search is { Length: > 0 })
            return readAsync();
        var key = string.Create(CultureInfo.InvariantCulture,
            $"products:{query.BrandId:N}:{query.TypeId:N}:{query.OrderBy}:{query.OrderByAsc}:{query.Offset ?? 0}:{query.Count}");
        // The same is true for pages behind the end and for brands that do not exist.
        return cache.GetAsync(key, readAsync, cancelToken, page => page.Items.Any());

        Task<PaginationDTO<ProductListItemDTO>> readAsync() =>
            forSale.Filter(query).Order(query).Select(ProductQueries.ToListItem).PerformQuery((IPaginationInput)query, cancelToken);
    }

    public async Task<ProductDTO> GetAsync(Guid id, CancellationToken cancelToken) =>
        await cache.GetAsync($"product:{id:N}",
            () => forSale.Where(p => p.Id == id).Select(ProductQueries.ToProduct).SingleOrDefaultAsync(cancelToken), cancelToken)
        ?? throw Errors.ProductNotFound();
}
