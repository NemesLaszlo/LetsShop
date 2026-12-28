using System.Data;
using System.Data.Common;
using System.Linq.Expressions;
using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Services.Catalog.Models.Names;
using LetsShop.Services.Catalog.Models.Names.DTOs;
using LetsShop.Services.Catalog.Services.Caching;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Catalog.Services.Names;

/// <summary>The work for brands and types. What differs is in the classes below it.</summary>
internal abstract class CatalogNameService<T>(ICatalogDbContext db, IShopAuditService audit, ICatalogCacheService cache) : ICatalogNameService
    where T : class, ICatalogName
{
    protected ICatalogDbContext Db => db;

    protected abstract DbSet<T> Rows { get; }

    /// <summary>The name of the list in the cache.</summary>
    protected abstract string CacheKey { get; }

    protected abstract AuditKind Created { get; }

    protected abstract AuditKind Renamed { get; }

    protected abstract AuditKind Deleted { get; }

    /// <summary>Whether no product uses a row.</summary>
    protected abstract Expression<Func<T, bool>> IsUnused { get; }

    protected abstract T New(string name, string nameKey);

    protected abstract AppException NotFound();

    protected abstract AppException InUse();

    public Task<IReadOnlyList<CatalogNameDTO>> ListForShopAsync(CancellationToken cancelToken) =>
        cache.GetAsync(CacheKey, () => ListAsync(cancelToken), cancelToken);

    public async Task<IReadOnlyList<CatalogNameDTO>> ListAsync(CancellationToken cancelToken)
    {
        var rows = await Rows.AsNoTracking().ToArrayAsync(cancelToken);
        // Here and not in the database, because each engine has its own order. The lists are short.
        return [.. rows.OrderBy(r => r.Name.ToLowerInvariant(), StringComparer.Ordinal).ThenBy(r => r.Id).Select(toDto)];
    }

    public async Task<CatalogNameDTO> CreateAsync(string name, CancellationToken cancelToken)
    {
        name = name.Trim();
        var row = New(name, NameKeys.Of(name));
        Rows.Add(row);
        audit.Add(Created, name);
        await saveAsync(row, cancelToken);
        return toDto(row);
    }

    public async Task<CatalogNameDTO> RenameAsync(Guid id, string name, CancellationToken cancelToken)
    {
        name = name.Trim();
        var row = await Rows.SingleOrDefaultAsync(r => r.Id == id, cancelToken) ?? throw NotFound();
        if (row.Name == name)
            return toDto(row);
        audit.Add(Renamed, name, [new("Name", row.Name, name)]);
        row.Name = name;
        row.NameKey = NameKeys.Of(name);
        await saveAsync(row, cancelToken);
        return toDto(row);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancelToken)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken))
        {
            var row = Rows.Where(r => r.Id == id);
            var name = await row.Select(r => r.Name).SingleOrDefaultAsync(cancelToken) ?? throw NotFound();
            int deleted;
            try
            {
                deleted = await row.Where(IsUnused).ExecuteDeleteAsync(cancelToken);
            }
            catch (DbException)
            {
                // A new product took it in the same moment, and the database refuses. Each engine has its own error for it, so look.
                await transaction.RollbackAsync(CancellationToken.None);
                if (await row.Where(IsUnused).AnyAsync(cancelToken))
                    throw;
                deleted = 0;
            }
            if (deleted == 0)
                throw await row.AnyAsync(cancelToken) ? InUse() : NotFound();
            audit.Add(Deleted, name);
            await db.SaveChangesAsync(cancelToken);
            await transaction.CommitAsync(cancelToken);
        }
        await cache.ClearAsync();
    }

    private async Task saveAsync(T row, CancellationToken cancelToken)
    {
        try
        {
            await db.SaveChangesAsync(cancelToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw NotFound(); // somebody deleted it meanwhile
        }
        catch (DbUpdateException)
        {
            var (id, key) = (row.Id, row.NameKey);
            if (await Rows.AnyAsync(r => r.NameKey == key && r.Id != id, cancelToken))
                throw Errors.NameTaken();
            throw;
        }
        await cache.ClearAsync();
    }

    private static CatalogNameDTO toDto(T row) => new() { Id = row.Id, Name = row.Name };
}
