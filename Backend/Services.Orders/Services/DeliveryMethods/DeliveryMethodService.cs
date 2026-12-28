using System.Globalization;
using LetsShop.Common;
using LetsShop.Common.Services.Amounts;
using LetsShop.Common.Services.Audit;
using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.DeliveryMethods;
using LetsShop.Services.Orders.Models.DeliveryMethods.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Orders.Services.DeliveryMethods;

internal sealed class DeliveryMethodService(IOrdersDbContext db, IShopAuditService audit, IOptionsMonitor<ShopSettings> settings)
    : IDeliveryMethodService
{
    public async Task<IReadOnlyList<DeliveryMethodDTO>> ListForShopAsync(CancellationToken cancelToken) =>
    [
        .. (await readAsync(db.DeliveryMethods.Where(m => m.IsActive), cancelToken)).Select(m => new DeliveryMethodDTO
        {
            Id = m.Id,
            Name = m.Name,
            DeliveryTime = m.DeliveryTime,
            Description = m.Description,
            Price = m.Price
        })
    ];

    public async Task<IReadOnlyList<AdminDeliveryMethodDTO>> ListAsync(CancellationToken cancelToken) =>
        [.. (await readAsync(db.DeliveryMethods, cancelToken)).Select(toAdminDto)];

    public async Task<AdminDeliveryMethodDTO> CreateAsync(SaveDeliveryMethodDTO input, CancellationToken cancelToken)
    {
        var method = new DeliveryMethod
        {
            Name = input.Name.Trim(),
            DeliveryTime = input.DeliveryTime.Trim(),
            Description = input.Description.Trim(),
            Price = input.Price,
            IsActive = input.IsActive,
            Position = input.Position
        };
        db.DeliveryMethods.Add(method);
        audit.Add(AuditKind.DeliveryMethodCreated, method.Name, [.. auditedValues(method).Select(v => new AuditedChange(v.Field, null, v.Value))]);
        await db.SaveChangesAsync(cancelToken);
        return toAdminDto(method);
    }

    public async Task<AdminDeliveryMethodDTO> ChangeAsync(Guid id, SaveDeliveryMethodDTO input, CancellationToken cancelToken)
    {
        var method = await db.DeliveryMethods.SingleOrDefaultAsync(m => m.Id == id, cancelToken) ?? throw Errors.DeliveryMethodNotFound();
        var (before, description) = (auditedValues(method), method.Description);
        method.Name = input.Name.Trim();
        method.DeliveryTime = input.DeliveryTime.Trim();
        method.Description = input.Description.Trim();
        method.Price = input.Price;
        method.IsActive = input.IsActive;
        method.Position = input.Position;

        var changes = before.Zip(auditedValues(method), (old, now) => new AuditedChange(old.Field, old.Value, now.Value))
            .Where(c => c.Old != c.New).ToList();
        if (method.Description != description)
            changes.Add(new(nameof(DeliveryMethod.Description), null, null)); // that it is another one is enough
        if (changes.Count > 0)
        {
            audit.Add(AuditKind.DeliveryMethodChanged, method.Name, changes);
            await db.SaveChangesAsync(cancelToken);
        }
        return toAdminDto(method);
    }

    // The order of equal positions is decided here, because each engine compares names in its own way. The list is short.
    private static async Task<IEnumerable<DeliveryMethod>> readAsync(IQueryable<DeliveryMethod> methods, CancellationToken cancelToken) =>
        (await methods.AsNoTracking().ToArrayAsync(cancelToken))
            .OrderBy(m => m.Position).ThenBy(m => m.Name.ToLowerInvariant(), StringComparer.Ordinal).ThenBy(m => m.Id);

    // In the audit, where people read it.
    private (string Field, string Value)[] auditedValues(DeliveryMethod method) =>
    [
        ("Name", method.Name),
        ("Delivery time", method.DeliveryTime),
        ("Price", Money.Format(method.Price, settings.CurrentValue.Currency)),
        ("Position", method.Position.ToString(CultureInfo.InvariantCulture)),
        ("Active", $"{method.IsActive}")
    ];

    private static AdminDeliveryMethodDTO toAdminDto(DeliveryMethod method) => new()
    {
        Id = method.Id,
        Name = method.Name,
        DeliveryTime = method.DeliveryTime,
        Description = method.Description,
        Price = method.Price,
        IsActive = method.IsActive,
        Position = method.Position
    };
}
