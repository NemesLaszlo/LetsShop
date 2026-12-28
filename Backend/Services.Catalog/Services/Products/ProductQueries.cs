using System.Linq.Expressions;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Catalog.Models.Products.DTOs;

namespace LetsShop.Services.Catalog.Services.Products;

/// <summary>How products are found, ordered and shown, the same for customers and administrators.</summary>
internal static class ProductQueries
{
    public static readonly Expression<Func<Product, ProductListItemDTO>> ToListItem = product => new()
    {
        Id = product.Id,
        Name = product.Name,
        Price = product.Price,
        Brand = product.Brand.Name,
        Type = product.ProductType.Name,
        PictureId = product.Pictures.OrderBy(p => p.Position).ThenBy(p => p.Id).Select(p => (Guid?)p.Id).FirstOrDefault(),
        Availability = product.Stock == 0 ? Availability.SoldOut : product.Stock <= Product.LowStock ? Availability.LowStock : Availability.InStock
    };

    public static readonly Expression<Func<Product, ProductDTO>> ToProduct = product => new()
    {
        Id = product.Id,
        Name = product.Name,
        Description = product.Description,
        Price = product.Price,
        Brand = product.Brand.Name,
        Type = product.ProductType.Name,
        PictureId = product.Pictures.OrderBy(p => p.Position).ThenBy(p => p.Id).Select(p => (Guid?)p.Id).FirstOrDefault(),
        PictureIds = product.Pictures.OrderBy(p => p.Position).ThenBy(p => p.Id).Select(p => p.Id).ToList(),
        Availability = product.Stock == 0 ? Availability.SoldOut : product.Stock <= Product.LowStock ? Availability.LowStock : Availability.InStock,
        Stock = product.Stock <= Product.LowStock ? product.Stock : null
    };

    public static readonly Expression<Func<Product, AdminProductDTO>> ToAdminProduct = product => new()
    {
        Id = product.Id,
        Name = product.Name,
        Description = product.Description,
        Price = product.Price,
        Stock = product.Stock,
        IsActive = product.IsActive,
        Brand = new() { Id = product.BrandId, Name = product.Brand.Name },
        Type = new() { Id = product.ProductTypeId, Name = product.ProductType.Name },
        PictureIds = product.Pictures.OrderBy(p => p.Position).ThenBy(p => p.Id).Select(p => p.Id).ToList()
    };

    public static IQueryable<Product> Filter(this IQueryable<Product> products, QueryProductDTO query)
    {
        if (query.BrandId is { } brandId)
            products = products.Where(p => p.BrandId == brandId);
        if (query.TypeId is { } typeId)
            products = products.Where(p => p.ProductTypeId == typeId);
        if (query.Search is { Length: > 0 } search)
        {
            // Literally: a % is a percent sign. Entity Framework takes care of that.
            var part = search.ToLowerInvariant();
            products = products.Where(p => p.SearchName.Contains(part));
        }
        return products;
    }

    /// <summary>
    /// Products of the same price are in the order of their names, whichever way the prices go. The id at the end decides between products
    /// that are equal otherwise: without it, one of them could be on two pages and the other one on none.
    /// </summary>
    public static IQueryable<Product> Order(this IQueryable<Product> products, QueryProductDTO query) => (query.OrderBy, query.OrderByAsc) switch
    {
        (ProductOrder.Price, true) => products.OrderBy(p => p.Price).ThenBy(p => p.SearchName).ThenBy(p => p.Id),
        (ProductOrder.Price, false) => products.OrderByDescending(p => p.Price).ThenBy(p => p.SearchName).ThenBy(p => p.Id),
        (_, true) => products.OrderBy(p => p.SearchName).ThenBy(p => p.Id),
        (_, false) => products.OrderByDescending(p => p.SearchName).ThenByDescending(p => p.Id)
    };
}
