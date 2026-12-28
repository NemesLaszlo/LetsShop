using LetsShop.Services.Email.Models;

namespace LetsShop.Services.Email.Services.Outbox;

internal sealed class OutboxService(IEmailDbContext db, IEmailSender sender, TimeProvider time) : IOutboxService
{
    public bool IsEnabled => sender.IsEnabled;

    public async Task AddAsync(EmailMessage message, Guid? buyerOf, CancellationToken cancelToken)
    {
        // Also without a mail server, because that is how most developers run the shop.
        if (db.Database.CurrentTransaction == null)
            throw new InvalidOperationException("A mail is written in the transaction of the change that it tells about, and there is none.");
        if (!IsEnabled)
            return;
        db.OutboxEmails.Add(new()
        {
            ToAddress = message.To,
            Subject = message.Subject,
            Body = new(message.Text, message.Html),
            OrderId = buyerOf,
            CreatedAt = time.GetUtcNow().UtcDateTime
        });
        await db.SaveChangesAsync(cancelToken);
    }
}
