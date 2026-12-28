using LetsShop.Common.Services.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Email.Services.Outbox;

/// <summary>Deletes what is left of old mails: to whom, about what and when. A mail that waits stays.</summary>
internal sealed class OutboxCleanUpService(IEmailDbContext db, TimeProvider time) : ICleanUpService
{
    private static readonly TimeSpan keep = TimeSpan.FromDays(30);

    public string Name => "mails";

    public Task<int> CleanUpAsync(CancellationToken cancelToken)
    {
        var limit = time.GetUtcNow().UtcDateTime - keep;
        // For one that was given up, only the time when it was written is known.
        return db.OutboxEmails.Where(m => m.SentAt < limit || m.SentAt == null && m.Body == null && m.CreatedAt < limit)
            .ExecuteDeleteAsync(cancelToken);
    }
}
