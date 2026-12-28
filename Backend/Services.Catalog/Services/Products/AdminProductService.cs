using System.Data;
using System.Globalization;
using CommonLibraries;
using CommonLibraries.Core.Pagination;
using LetsShop.Common;
using LetsShop.Common.Services.Amounts;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Saving;
using LetsShop.Common.Settings;
using LetsShop.Services.Catalog.Models.Products;
using LetsShop.Services.Catalog.Models.Products.DTOs;
using LetsShop.Services.Catalog.Services.Caching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Catalog.Services.Products;

internal sealed class AdminProductService(ICatalogDbContext db, IShopAuditService audit, ICatalogCacheService cache,
    IOptionsMonitor<ShopSettings> settings, TimeProvider time) : IAdminProductService
{
    // In the audit, where people read it.
    private const string Active = "Active";

    private DateTime now => time.GetUtcNow().UtcDateTime;

    public Task<PaginationDTO<AdminProductDTO>> SearchAsync(QueryAdminProductDTO query, CancellationToken cancelToken)
    {
        var products = db.Products.AsNoTracking().Filter(query);
        if (query.IsActive is { } isActive)
            products = products.Where(p => p.IsActive == isActive);
        if (query.LowStock == true)
            products = products.Where(p => p.Stock <= Product.LowStock);
        return products.Order(query).Select(ProductQueries.ToAdminProduct).PerformQuery((IPaginationInput)query, cancelToken);
    }

    public async Task<AdminProductDTO> GetAsync(Guid id, CancellationToken cancelToken) =>
        await db.Products.AsNoTracking().Where(p => p.Id == id).Select(ProductQueries.ToAdminProduct).SingleOrDefaultAsync(cancelToken)
        ?? throw Errors.ProductNotFound();

    public async Task<AdminProductDTO> CreateAsync(CreateProductDTO input, CancellationToken cancelToken)
    {
        await checkNamesAsync(input, cancelToken);
        var name = input.Name.Trim();
        var product = new Product
        {
            Name = name,
            SearchName = name.ToLowerInvariant(),
            Description = input.Description,
            Price = input.Price,
            Stock = input.Stock,
            IsActive = input.IsActive,
            BrandId = input.BrandId,
            ProductTypeId = input.TypeId,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Products.Add(product);
        audit.Add(AuditKind.ProductCreated, name,
            [new(nameof(Product.Name), null, name), new(nameof(Product.Price), null, format(input.Price)), new(Active, null, $"{input.IsActive}")]);
        await saveAsync(input, cancelToken);
        return await GetAsync(product.Id, cancelToken);
    }

    public async Task<AdminProductDTO> ChangeAsync(Guid id, ChangeProductDTO input, CancellationToken cancelToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id, cancelToken) ?? throw Errors.ProductNotFound();
        await checkNamesAsync(input, cancelToken);
        var name = input.Name.Trim();
        var changes = findChanges(product, input, name);
        if (changes.Count > 0)
        {
            product.Name = name;
            product.SearchName = name.ToLowerInvariant();
            product.Description = input.Description;
            product.Price = input.Price;
            product.IsActive = input.IsActive;
            product.BrandId = input.BrandId;
            product.ProductTypeId = input.TypeId;
            product.UpdatedAt = now;
            audit.Add(AuditKind.ProductChanged, name, changes);
            await saveAsync(input, cancelToken);
        }
        return await GetAsync(id, cancelToken);
    }

    public async Task<AdminProductDTO> ChangeStockAsync(Guid id, ChangeStockDTO input, CancellationToken cancelToken)
    {
        if (input.Change == 0)
            return await GetAsync(id, cancelToken);
        // Both limits are in the condition, so the database looks at them in the moment in which it changes the row.
        var (least, most) = (-(long)input.Change, int.MaxValue - (long)input.Change);
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken))
        {
            var row = db.Products.AsNoTracking().Where(p => p.Id == id);
            var changedAt = now;
            var changed = await row.Where(p => p.Stock >= least && p.Stock <= most).ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Stock, p => p.Stock + input.Change).SetProperty(p => p.UpdatedAt, changedAt), cancelToken);
            // After the change nobody else can touch the row until the commit, so this is the stock that the change made.
            var product = await row.Select(p => new { p.Name, p.Stock }).SingleOrDefaultAsync(cancelToken) ?? throw Errors.ProductNotFound();
            if (changed == 0)
                throw input.Change < 0 ? Errors.StockWouldBeNegative() : Errors.InvalidInput("The stock would be too large.");
            audit.Add(AuditKind.StockChanged, product.Name, stockChanges(input, product.Stock));
            await db.SaveChangesAsync(cancelToken);
            await transaction.CommitAsync(cancelToken);
        }
        await cache.ClearAsync();
        return await GetAsync(id, cancelToken);
    }

    private static List<AuditedChange> stockChanges(ChangeStockDTO input, int stock)
    {
        List<AuditedChange> changes =
        [
            new("Change", null, input.Change.ToString("+0;-0;0", CultureInfo.InvariantCulture)),
            new(nameof(Product.Stock), (stock - input.Change).ToString(CultureInfo.InvariantCulture), stock.ToString(CultureInfo.InvariantCulture))
        ];
        if (!string.IsNullOrWhiteSpace(input.Note))
            changes.Add(new("Note", null, input.Note.Trim()));
        return changes;
    }

    /// <summary>What differs. Of a description, a brand and a type only that it is another one.</summary>
    private List<AuditedChange> findChanges(Product old, ChangeProductDTO input, string name)
    {
        var changes = new List<AuditedChange>();
        if (old.Name != name)
            changes.Add(new(nameof(Product.Name), old.Name, name));
        if (old.Price != input.Price)
            changes.Add(new(nameof(Product.Price), format(old.Price), format(input.Price)));
        if (old.IsActive != input.IsActive)
            changes.Add(new(Active, $"{old.IsActive}", $"{input.IsActive}"));
        if (old.Description != input.Description)
            changes.Add(new(nameof(Product.Description), null, null));
        if (old.BrandId != input.BrandId)
            changes.Add(new(nameof(Product.Brand), null, null));
        if (old.ProductTypeId != input.TypeId)
            changes.Add(new("Type", null, null));
        return changes;
    }

    private async Task checkNamesAsync(ChangeProductDTO input, CancellationToken cancelToken)
    {
        if (!await db.Brands.AnyAsync(b => b.Id == input.BrandId, cancelToken))
            throw Errors.BrandNotFound();
        if (!await db.ProductTypes.AnyAsync(t => t.Id == input.TypeId, cancelToken))
            throw Errors.ProductTypeNotFound();
    }

    private async Task saveAsync(ChangeProductDTO input, CancellationToken cancelToken)
    {
        try
        {
            await db.SaveDespiteDeadlocksAsync(cancelToken);
        }
        catch (DbUpdateException)
        {
            await checkNamesAsync(input, cancelToken); // somebody may have deleted the brand or the type since the first check
            throw;
        }
        await cache.ClearAsync();
    }

    private string format(long price) => Money.Format(price, settings.CurrentValue.Currency);
}
