using System.Linq.Expressions;
using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Services.Catalog.Models.Names;
using LetsShop.Services.Catalog.Services.Caching;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Catalog.Services.Names;

internal sealed class BrandService(ICatalogDbContext db, IShopAuditService audit, ICatalogCacheService cache)
    : CatalogNameService<Brand>(db, audit, cache), IBrandService
{
    protected override DbSet<Brand> Rows => Db.Brands;

    protected override string CacheKey => "brands";

    protected override AuditKind Created => AuditKind.BrandCreated;

    protected override AuditKind Renamed => AuditKind.BrandRenamed;

    protected override AuditKind Deleted => AuditKind.BrandDeleted;

    protected override Expression<Func<Brand, bool>> IsUnused => brand => !Db.Products.Any(p => p.BrandId == brand.Id);

    protected override Brand New(string name, string nameKey) => new() { Name = name, NameKey = nameKey };

    protected override AppException NotFound() => Errors.BrandNotFound();

    protected override AppException InUse() => Errors.BrandInUse();
}
