namespace LetsShop.Common.Services.Audit;

/// <summary>Writes the audit of the shop.</summary>
public interface IShopAuditService
{
    /// <summary>
    /// Adds an entry to the changes of the request. It is saved together with them, so a change that is rolled back leaves no entry.
    /// </summary>
    /// <param name="kind">What happened.</param>
    /// <param name="target">
    /// What it happened to: the name of a product, the number of an order. Never the name, the email or the address of a customer, the text
    /// of a note on an order or of a refund, or an id of Stripe.
    /// </param>
    /// <param name="changes">The fields that changed.</param>
    /// <param name="actor">Who did it.</param>
    void Add(AuditKind kind, string target, IReadOnlyCollection<AuditedChange>? changes = null, AuditedActor actor = AuditedActor.Administrator);
}
