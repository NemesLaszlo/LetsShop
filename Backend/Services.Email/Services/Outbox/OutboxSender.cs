using System.Data;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Common.Services.Orders;
using LetsShop.Services.Email.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsShop.Services.Email.Services.Outbox;

internal sealed class OutboxSender(IEmailDbContext db, IEmailSender sender, ICrashPointService crashPoints, IServiceScopeFactory scopes,
    TimeProvider time, ILogger<OutboxSender> log) : IOutboxSender
{
    /// <summary>A mail is claimed, and the mail server does not have it yet.</summary>
    internal const string Claimed = "mail: claimed";

    /// <summary>The mail server has the mail, and the database does not know it yet.</summary>
    internal const string Sent = "mail: sent";

    /// <summary>A mail is too old, and nothing says so yet.</summary>
    internal const string TooOld = "mail: too old";

    private const int BatchSize = 50;

    private static readonly TimeSpan claimTime = TimeSpan.FromMinutes(5);

    // Shorter than the claim: another server would otherwise send a mail that this one is still sending.
    private static readonly TimeSpan longestTry = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan longestWait = TimeSpan.FromDays(3);

    private DateTime now => time.GetUtcNow().UtcDateTime;

    public async Task SendWaitingAsync(CancellationToken cancelToken)
    {
        // Also when somebody has removed the mail server since: the text of a mail is not kept forever.
        await giveUpOldOnesAsync(cancelToken);
        if (!sender.IsEnabled)
            return;
        while (await findNextAsync(cancelToken) is { Length: > 0 } ids)
            foreach (var id in ids)
                if (await claimAsync(id, cancelToken) is { } mail)
                    await sendAsync(mail, cancelToken);
    }

    private Task<Guid[]> findNextAsync(CancellationToken cancelToken) =>
        sendable(now).OrderBy(m => m.CreatedAt).Select(m => m.Id).Take(BatchSize).ToArrayAsync(cancelToken);

    /// <returns>The mail, or null when another server was faster.</returns>
    private async Task<OutboxEmail?> claimAsync(Guid id, CancellationToken cancelToken)
    {
        var until = now + claimTime;
        // The database looks at the condition and changes the row in one step, so two servers cannot both change it.
        var changed = await sendable(now).Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.ClaimedUntil, until), cancelToken);
        return changed == 0 ? null : await db.OutboxEmails.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id && m.Body != null, cancelToken);
    }

    private async Task sendAsync(OutboxEmail mail, CancellationToken cancelToken)
    {
        await crashPoints.ReachedAsync(Claimed);
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancelToken);
            limit.CancelAfter(longestTry);
            await sender.SendAsync(new(mail.ToAddress, mail.Subject, mail.Body!.Text, mail.Body.Html), limit.Token);
        }
        // When the application stops, nobody knows how far the mail came. The claim ends by itself, and then it is tried again.
        catch (Exception ex) when (!cancelToken.IsCancellationRequested)
        {
            await noteFailureAsync(mail, ex, cancelToken);
            return;
        }
        await crashPoints.ReachedAsync(Sent);
        var sentAt = now;
        // Without the token: the mail is out, and an application that stops now would send it again after its next start.
        await db.OutboxEmails.Where(m => m.Id == mail.Id && m.SentAt == null).ExecuteUpdateAsync(s => s
            .SetProperty(m => m.SentAt, sentAt).SetProperty(m => m.Body, (EmailBody?)null).SetProperty(m => m.ClaimedUntil, (DateTime?)null),
            CancellationToken.None);
    }

    private async Task noteFailureAsync(OutboxEmail mail, Exception reason, CancellationToken cancelToken)
    {
        var failed = mail.Attempts + 1;
        var next = now + Retries.WaitAfter(failed);
        // Only while the claim is still ours. If it ended meanwhile, another server may be sending the mail right now.
        await db.OutboxEmails.Where(m => m.Id == mail.Id && m.SentAt == null && m.ClaimedUntil == mail.ClaimedUntil)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Attempts, failed).SetProperty(m => m.ClaimedUntil, next), cancelToken);
        // Mail servers like to repeat the address in their answer, and it does not belong in the log.
        var answer = reason is OperationCanceledException
            ? $"it took longer than {longestTry.TotalMinutes:0} minutes"
            : reason.Message.Replace(mail.ToAddress, "(the address)", StringComparison.OrdinalIgnoreCase);
        log.LogWarning("The mail {Id} could not be sent. Failed tries: {Failed}, the next one is at {Next:u}. If this happens to every mail, "
            + "check EmailSettings and the mail server. The reason: {Reason}", mail.Id, failed, next, answer);
    }

    private async Task giveUpOldOnesAsync(CancellationToken cancelToken)
    {
        var limit = now - longestWait;
        var old = await due(now).Where(m => m.CreatedAt <= limit).OrderBy(m => m.CreatedAt).Select(m => m.Id).ToArrayAsync(cancelToken);
        foreach (var id in old)
            try
            {
                await giveUpAsync(id, cancelToken);
            }
            catch (Exception ex) when (!cancelToken.IsCancellationRequested)
            {
                log.LogError(ex, "The mail {Id} is too old to be sent, but that could not be saved. The next run tries it again", id);
            }
    }

    private async Task giveUpAsync(Guid id, CancellationToken cancelToken)
    {
        await crashPoints.ReachedAsync(TooOld);
        // A scope for each: rows that could not be saved for one mail would otherwise be saved, and fail again, with the next one.
        await using var scope = scopes.CreateAsyncScope();
        var ownDb = scope.ServiceProvider.GetRequiredService<IEmailDbContext>();
        var mail = await ownDb.OutboxEmails.Where(m => m.Id == id).Select(m => new { m.Subject, m.OrderId }).SingleAsync(cancelToken);
        await using var transaction = await ownDb.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
        // The order first, as in every transaction that changes one. Two that take the same rows in another order wait for each other.
        if (mail.OrderId is { } orderId)
            await scope.ServiceProvider.GetRequiredService<IOrderAttentionService>().SetAsync(orderId, attentionFor(mail.Subject), cancelToken);
        var changed = await ownDb.OutboxEmails.Where(m => m.Id == id && m.SentAt == null && m.Body != null)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Body, (EmailBody?)null), cancelToken);
        // Another server was faster, or has sent it after all. What this one wrote about the order goes with the transaction.
        if (changed == 0)
            return;
        await transaction.CommitAsync(cancelToken);
        log.LogWarning("The mail {Id} could not be sent for {Days} days and is given up, so nobody gets it. Earlier entries with this id say why",
            id, longestWait.Days);
    }

    private static string attentionFor(string subject)
    {
        const string start = "The mail about \"";
        const string end = "\" could not be sent";
        var room = IOrderAttentionService.TextLength - start.Length - end.Length;
        return $"{start}{(subject.Length <= room ? subject : $"{subject[..(room - 1)]}…")}{end}";
    }

    /// <summary>Mails that no server is sending and that do not wait for their next try. A mail without a body is sent or given up.</summary>
    private IQueryable<OutboxEmail> due(DateTime at) =>
        db.OutboxEmails.Where(m => m.SentAt == null && m.Body != null && (m.ClaimedUntil == null || m.ClaimedUntil <= at));

    private IQueryable<OutboxEmail> sendable(DateTime at)
    {
        var limit = at - longestWait;
        return due(at).Where(m => m.CreatedAt > limit);
    }
}
