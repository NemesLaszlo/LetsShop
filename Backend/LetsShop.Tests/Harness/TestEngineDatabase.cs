using LetsShop.Common.Settings;
using LetsShop.Database;
using LetsShop.Services.App.Models.Jobs;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LetsShop.Tests.Harness;

/// <summary>A database of its own on one engine. It is empty at first, and deleted afterwards.</summary>
public sealed class TestEngineDatabase : IAsyncDisposable
{
    private readonly TempFolder _folder = new();

    public TestEngineDatabase(InternalDbType type, string? schema = null)
    {
        if (type != InternalDbType.Sqlite)
            LiveServers.Need();
        Connection = new(type, type == InternalDbType.Sqlite
            ? $"Data Source={_folder.PathOf("test.db")}"
            : LiveServers.ConnectionTo(type, $"test_{Guid.NewGuid():N}"), schema);
    }

    public DatabaseConnection Connection { get; }

    /// <summary>What a server needs to use it.</summary>
    public (string, string)[] Settings =>
    [
        ("ConnectionStrings:InternalDbType", $"{Connection.Type}"), ("ConnectionStrings:InternalDb", Connection.ConnectionString),
        ("ConnectionStrings:Schema", Connection.Schema ?? "")
    ];

    /// <summary>A connection of its own, as another server has it.</summary>
    public AppDb Open() => AppDbFactory.Create(Connection);

    public async Task MigrateAsync()
    {
        await using var db = Open();
        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Begins a transaction that wins every deadlock: when it and another one wait for each other, the database ends the other one.
    /// PostgreSQL ends the one that has waited for a second, so let the other one wait first.
    /// </summary>
    public static async Task<IDbContextTransaction> BeginWinnerAsync(AppDb db)
    {
        var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        if (db.Database.IsSqlServer())
            await db.Database.ExecuteSqlRawAsync("SET DEADLOCK_PRIORITY HIGH");
        // MySQL ends the one that has changed fewer rows.
        db.JobRuns.AddRange(Enumerable.Range(0, 100).Select(_ => new JobRun { Job = $"{Guid.NewGuid()}", LastClaim = TestRows.Now }));
        await db.SaveChangesAsync();
        return transaction;
    }

    public async ValueTask DisposeAsync()
    {
        await using (var db = Open())
            await db.Database.EnsureDeletedAsync();
        _folder.Dispose();
    }
}
