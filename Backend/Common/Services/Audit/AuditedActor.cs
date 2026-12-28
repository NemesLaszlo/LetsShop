namespace LetsShop.Common.Services.Audit;

/// <summary>Who changed something.</summary>
public enum AuditedActor
{
    /// <summary>The account of the request.</summary>
    Administrator,

    /// <summary>Stripe: a refund from its Dashboard, a refund that failed, a dispute.</summary>
    Stripe,

    /// <summary>The shop itself, such as the refund of a late payment.</summary>
    Shop
}
