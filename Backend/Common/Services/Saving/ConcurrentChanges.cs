using System.Data.Common;
using System.Globalization;
using CommonLibraries;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace LetsShop.Common.Services.Saving;

/// <summary>
/// For changes that the database refuses because somebody else changes the same rows at the same moment. The whole transaction can be
/// repeated then.
/// </summary>
public static class ConcurrentChanges
{
    /// <summary>How often a change is tried before the shop gives up.</summary>
    public const int MostTries = 5;

    /// <summary>True when a foreign key refused a change: the row that it needs is gone, or another row still needs the one to delete.</summary>
    public static bool IsForeignKeyViolation(this Exception exception) =>
        exception.GetInnerException<DbException>() is { } error && error.GetType().Name switch
        {
            // The second one, SQLITE_CONSTRAINT_TRIGGER, comes from a key with ON DELETE RESTRICT.
            "SqliteException" => numberOf(error, "SqliteExtendedErrorCode") is 787 or 1811,
            "SqlException" => numberOf(error, "Number") == 547,
            // ER_NO_REFERENCED_ROW and ER_ROW_IS_REFERENCED, each without and with the name of the key
            "MySqlException" => numberOf(error, "Number") is 1216 or 1217 or 1451 or 1452,
            // foreign_key_violation, and restrict_violation for a key with ON DELETE RESTRICT since PostgreSQL 18
            _ => error.SqlState is "23503" or "23001"
        };

    /// <summary>
    /// True when two transactions waited for each other and the database ended this one. Never on SQLite, where only one writes at a time.
    /// EF Core can put this error into an <see cref="InvalidOperationException"/>, so a catch block for database errors alone misses it.
    /// </summary>
    public static bool IsDeadlock(this Exception exception) =>
        exception.GetInnerException<DbException>() is { } error && error.GetType().Name switch
        {
            "SqliteException" => false,
            "SqlException" => numberOf(error, "Number") == 1205,
            "MySqlException" => numberOf(error, "Number") == 1213,
            _ => error.SqlState == "40P01"
        };

    /// <summary>
    /// Saves the changes of the context, and tries again when the database ended them as a deadlock. Call it outside a transaction, because
    /// the deadlock ends that one too.
    /// </summary>
    public static async Task SaveDespiteDeadlocksAsync(this IDbContext db, CancellationToken cancelToken)
    {
        for (var tries = 1; tries < MostTries; tries++)
        {
            try
            {
                await db.SaveChangesAsync(cancelToken);
                return;
            }
            catch (Exception ex) when (ex.IsDeadlock())
            {
                // Nothing was saved, and the context still has the changes.
            }
        }
        await db.SaveChangesAsync(cancelToken);
    }

    /// <summary>Forgets the changes of a transaction that failed. Otherwise the next save would write them too.</summary>
    public static void ForgetChanges(this IDbContext db) => db.Database.GetService<ICurrentDbContext>().Context.ChangeTracker.Clear();

    // By name, because this project does not know the providers of the databases.
    private static int numberOf(DbException error, string property) =>
        Convert.ToInt32(error.GetType().GetProperty(property)?.GetValue(error), CultureInfo.InvariantCulture);
}
