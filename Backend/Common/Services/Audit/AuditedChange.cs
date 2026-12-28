namespace LetsShop.Common.Services.Audit;

/// <summary>One field of a change.</summary>
/// <param name="Field">The name of the field.</param>
/// <param name="Old">The value before, or null when there was none.</param>
/// <param name="New">The value now, or null when there is none. Both are null for a field whose values do not belong into the audit.</param>
public sealed record AuditedChange(string Field, string? Old, string? New);
