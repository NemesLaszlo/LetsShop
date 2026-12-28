namespace LetsShop.Services.Email.Services.Outbox;

/// <summary>Sends the mails that wait.</summary>
public interface IOutboxSender
{
    /// <summary>
    /// Sends every mail that is due, and gives up those that are too old. All servers can do it at the same moment: each mail is sent by the
    /// one that claims it. A mail comes twice only when a server dies after sending it and before it could write that down.
    /// </summary>
    Task SendWaitingAsync(CancellationToken cancelToken);
}
