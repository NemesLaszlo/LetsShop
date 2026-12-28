using CommonLibraries;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Common.Services.Saving;

/// <summary>Saves rows of which there can be only one, such as a brand with a name or the basket of an account.</summary>
public static class UniqueRows
{
    /// <summary>
    /// Saves the changes of the context, unless somebody else has the unique value already. Call it outside a transaction: after a refused
    /// insert, PostgreSQL takes no other statement in the same one.
    /// </summary>
    /// <remarks>
    /// Each engine reports a refused insert in its own way, so this looks for the other row instead. There may be none: when two requests
    /// wait for a third one that is rolled back, MySQL ends one of the two as a deadlock before the other has saved its row. So it then
    /// tries again.
    /// </remarks>
    /// <param name="db">The context with the new or changed row.</param>
    /// <param name="isTaken">Looks for the row of somebody else.</param>
    /// <param name="cancelToken">Stops it.</param>
    /// <returns>False when somebody else has it. The context still has the change then: detach it before you save something else.</returns>
    public static async Task<bool> TrySaveAsync(this IDbContext db, Func<Task<bool>> isTaken, CancellationToken cancelToken)
    {
        for (var tries = 1; ; tries++)
        {
            try
            {
                await db.SaveChangesAsync(cancelToken);
                return true;
            }
            catch (Exception ex) when (ex is DbUpdateException and not DbUpdateConcurrencyException || ex.IsDeadlock())
            {
                if (await isTaken())
                    return false;
                if (tries == ConcurrentChanges.MostTries)
                    throw;
            }
        }
    }
}
