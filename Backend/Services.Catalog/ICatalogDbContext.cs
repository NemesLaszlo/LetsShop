using CommonLibraries;
using LetsShop.Services.Catalog.Models.Names;
using LetsShop.Services.Catalog.Models.Products;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Catalog;

/// <summary>The tables of what the shop sells.</summary>
public interface ICatalogDbContext : IDbContext
{
    DbSet<Brand> Brands { get; }

    DbSet<ProductType> ProductTypes { get; }

    DbSet<Product> Products { get; }

    DbSet<ProductPicture> ProductPictures { get; }

    DbSet<PictureCleanUp> PictureCleanUps { get; }
}
