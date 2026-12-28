using System.Data;
using CommonLibraries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LetsShop.Common.Services.Saving;

public static class Transactions
{
    /// <summary>
    /// Begins a transaction in which each statement sees what others have committed by then. With the default of MySQL, a request that has
    /// waited for a row would go on with what was there before.
    /// </summary>
    public static Task<IDbContextTransaction> BeginAsync(this IDbContext db, CancellationToken cancelToken) =>
        db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
}
