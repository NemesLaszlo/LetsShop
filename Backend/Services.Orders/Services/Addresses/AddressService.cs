using System.Data;
using LetsShop.Common;
using LetsShop.Common.Settings;
using LetsShop.Services.Baskets;
using LetsShop.Services.Baskets.Services;
using LetsShop.Services.Orders.Models.Addresses;
using LetsShop.Services.Orders.Models.Addresses.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Orders.Services.Addresses;

internal sealed class AddressService(IOrdersDbContext db, IBasketDbContext baskets, IOptionsMonitor<ShopSettings> settings, TimeProvider time)
    : IAddressService
{
    public async Task<IReadOnlyList<AddressDTO>> ListAsync(Guid accountId, CancellationToken cancelToken)
    {
        var addresses = await db.Addresses.AsNoTracking().Where(a => a.AccountId == accountId).ToArrayAsync(cancelToken);
        // The ids begin with the time. Here and not in the database, because SQL Server orders ids in its own way.
        return [.. addresses.OrderByDescending(a => a.IsDefault).ThenBy(a => a.Id).Select(a => a.ToDto())];
    }

    public Task<AddressDTO> CreateAsync(Guid accountId, SaveAddressDTO input, CancellationToken cancelToken) =>
        saveAsync(accountId, input, async () =>
        {
            if (await db.Addresses.CountAsync(a => a.AccountId == accountId, cancelToken) >= Address.MaxPerAccount)
                throw Errors.AddressLimitReached();
            var address = input.ToAddress(accountId, input.IsDefault);
            db.Addresses.Add(address);
            return address;
        }, cancelToken);

    public Task<AddressDTO> ChangeAsync(Guid accountId, Guid id, SaveAddressDTO input, CancellationToken cancelToken) =>
        saveAsync(accountId, input, async () =>
        {
            var address = await db.Addresses.SingleOrDefaultAsync(a => a.Id == id && a.AccountId == accountId, cancelToken)
                ?? throw Errors.AddressNotFound();
            address.Take(input);
            address.IsDefault = input.IsDefault;
            return address;
        }, cancelToken);

    public async Task DeleteAsync(Guid accountId, Guid id, CancellationToken cancelToken)
    {
        if (await db.Addresses.Where(a => a.Id == id && a.AccountId == accountId).ExecuteDeleteAsync(cancelToken) == 0)
            throw Errors.AddressNotFound();
    }

    /// <summary>
    /// Saves an address while everything else that this account saves here waits, also its checkout. Otherwise two tabs could both save the
    /// tenth address, or each a default one. What makes them wait is the row of the basket, because an account has no other row in the shop.
    /// </summary>
    private async Task<AddressDTO> saveAsync(Guid accountId, SaveAddressDTO input, Func<Task<Address>> change, CancellationToken cancelToken)
    {
        if (!settings.CurrentValue.ShipsTo(input.Country))
            throw Errors.CountryNotServed();
        while (true)
        {
            var now = time.GetUtcNow().UtcDateTime;
            var basketId = await baskets.OfAccountAsync(accountId, now, cancelToken);
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelToken);
            if (!await baskets.UseAsync(basketId, now, cancelToken))
                continue; // It was deleted in this moment. The next round makes a new one.
            var address = await change();
            if (address.IsDefault)
                await db.Addresses.Where(a => a.AccountId == accountId && a.Id != address.Id && a.IsDefault)
                    .ExecuteUpdateAsync(s => s.SetProperty(a => a.IsDefault, false), cancelToken);
            try
            {
                await db.SaveChangesAsync(cancelToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw Errors.AddressNotFound(); // another tab deleted it meanwhile
            }
            await transaction.CommitAsync(cancelToken);
            return address.ToDto();
        }
    }
}
