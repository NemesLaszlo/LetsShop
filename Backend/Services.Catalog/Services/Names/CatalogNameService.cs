using System.Data;
using System.Linq.Expressions;
using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Services.Saving;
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
        var isDeleted = false;
        for (var tries = 1; !isDeleted; tries++)
        {
            try
            {
                await deleteRowAsync(id, cancelToken);
                isDeleted = true;
            }
            catch (Exception ex) when (ex.IsForeignKeyViolation() || ex.IsDeadlock())
            {
                // A product took it at the same moment. The next try sees that product, or deletes the row when the product was not saved.
                db.ForgetChanges();
                if (tries == ConcurrentChanges.MostTries)
                    throw InUse();
            }
        }
        await cache.ClearAsync();
    }

    private async Task deleteRowAsync(Guid id, CancellationToken cancelToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
        var row = Rows.Where(r => r.Id == id);
        var name = await row.Select(r => r.Name).SingleOrDefaultAsync(cancelToken) ?? throw NotFound();

        var deleted = await row.Where(IsUnused).ExecuteDeleteAsync(cancelToken);
        if (deleted == 0)
            throw await row.AnyAsync(cancelToken) ? InUse() : NotFound();

        audit.Add(Deleted, name);
        await db.SaveChangesAsync(cancelToken);
        await transaction.CommitAsync(cancelToken);
    }

    private async Task saveAsync(T row, CancellationToken cancelToken)
    {
        var (id, key) = (row.Id, row.NameKey);
        try
        {
            if (!await db.TrySaveAsync(() => Rows.AnyAsync(r => r.NameKey == key && r.Id != id, cancelToken), cancelToken))
                throw Errors.NameTaken();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw NotFound(); // somebody deleted it meanwhile
        }
        await cache.ClearAsync();
    }

    private static CatalogNameDTO toDto(T row) => new() { Id = row.Id, Name = row.Name };
}
