using LetsShop.Common.Services.Audit;

namespace LetsShop.Services.App.Services.Administration;

/// <summary>Writes nothing yet, because the application has no table for the audit.</summary>
internal sealed class ShopAuditService : IShopAuditService
{
    public void Add(AuditKind kind, string target, IReadOnlyCollection<AuditedChange>? changes, AuditedActor actor)
    {
    }
}
