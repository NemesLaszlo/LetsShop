using System.Linq.Expressions;
using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Services.Catalog.Models.Names;
using LetsShop.Services.Catalog.Services.Caching;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Catalog.Services.Names;

internal sealed class ProductTypeService(ICatalogDbContext db, IShopAuditService audit, ICatalogCacheService cache)
    : CatalogNameService<ProductType>(db, audit, cache), IProductTypeService
{
    protected override DbSet<ProductType> Rows => Db.ProductTypes;

    protected override string CacheKey => "types";

    protected override AuditKind Created => AuditKind.ProductTypeCreated;

    protected override AuditKind Renamed => AuditKind.ProductTypeRenamed;

    protected override AuditKind Deleted => AuditKind.ProductTypeDeleted;

    protected override Expression<Func<ProductType, bool>> IsUnused => type => !Db.Products.Any(p => p.ProductTypeId == type.Id);

    protected override ProductType New(string name, string nameKey) => new() { Name = name, NameKey = nameKey };

    protected override AppException NotFound() => Errors.ProductTypeNotFound();

    protected override AppException InUse() => Errors.ProductTypeInUse();
}
