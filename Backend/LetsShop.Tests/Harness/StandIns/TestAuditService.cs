using LetsShop.Common.Services.Audit;

namespace LetsShop.Tests.Harness.StandIns;

/// <summary>Remembers the entries, also of a request that saves nothing.</summary>
public sealed class TestAuditService : IShopAuditService
{
    private readonly List<Entry> _entries = [];

    public IReadOnlyList<Entry> Entries
    {
        get
        {
            lock (_entries)
                return [.. _entries];
        }
    }

    public void Add(AuditKind kind, string target, IReadOnlyCollection<AuditedChange>? changes, AuditedActor actor)
    {
        lock (_entries)
            _entries.Add(new(kind, target, changes ?? [], actor));
    }

    public sealed record Entry(AuditKind Kind, string Target, IReadOnlyCollection<AuditedChange> Changes, AuditedActor Actor);
}
