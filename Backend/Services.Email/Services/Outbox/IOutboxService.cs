using LetsShop.Services.Email.Models;

namespace LetsShop.Services.Email.Services.Outbox;

/// <summary>Takes mails that are sent soon after the transaction in which they were written.</summary>
/// <remarks>
/// Never for a mail with a link that signs in or sets a password: it would wait in the database, where whoever can read that could use it.
/// Send such a mail at once, with <see cref="IEmailSender"/>.
/// </remarks>
public interface IOutboxService
{
    /// <summary>False when no mail server is set. Then nothing is written, so that no old mails go out on the day somebody sets one.</summary>
    bool IsEnabled { get; }

    /// <summary>Writes a mail in the transaction of the caller. When that is rolled back, there is no mail.</summary>
    /// <param name="message">The mail.</param>
    /// <param name="buyerOf">The order, when its buyer gets the mail: it asks for attention if the mail cannot be sent. Null for all others.</param>
    /// <param name="cancelToken">Stops it.</param>
    /// <exception cref="InvalidOperationException">The caller has no transaction.</exception>
    Task AddAsync(EmailMessage message, Guid? buyerOf, CancellationToken cancelToken);
}
