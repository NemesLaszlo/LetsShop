using System.Text.Encodings.Web;
using System.Text.Json;
using CommonLibraries;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LetsShop.Services.Email.Models;

/// <summary>
/// A mail that waits to be sent. It is written in the transaction of the change that it tells about, so there is no mail about something
/// that was rolled back, and none is lost when the mail server is away.
/// </summary>
public class OutboxEmail : DbModel<OutboxEmail>
{
    // Only what JSON needs is encoded. The default would write six characters for each "<" of the HTML.
    private static readonly JsonSerializerOptions json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string ToAddress { get; init; }

    public required string Subject { get; init; }

    /// <summary>
    /// The text and the HTML, as JSON. Null once it was sent or given up, because it holds the name and the address of somebody.
    /// </summary>
    public EmailBody? Body { get; set; }

    /// <summary>The order whose buyer gets it, so that an administrator is told when it cannot be sent. Null for all other mails.</summary>
    public Guid? OrderId { get; init; }

    public required DateTime CreatedAt { get; init; }

    /// <summary>Until then a server is sending it, or it waits for another try. The time ends by itself when that server dies.</summary>
    public DateTime? ClaimedUntil { get; set; }

    /// <summary>How many tries failed.</summary>
    public int Attempts { get; set; }

    public DateTime? SentAt { get; set; }

    protected override void OnModelCreating(EntityTypeBuilder<OutboxEmail> builder)
    {
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.ToAddress).HasMaxLength(255);
        builder.Property(m => m.Subject).HasMaxLength(200);
        // Without a length: a paid order has a line for each product, and a mail that is too long would undo the payment with it.
        builder.Property(m => m.Body).HasConversion(body => JsonSerializer.Serialize(body, json),
            text => JsonSerializer.Deserialize<EmailBody>(text, json));
        builder.HasIndex(m => new { m.SentAt, m.CreatedAt });
    }
}
