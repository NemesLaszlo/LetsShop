using LetsShop.Common.Settings;
using LetsShop.Services.Orders.Models.Counters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Orders.Services.Preparation;

/// <summary>What the orders need before the first request.</summary>
internal sealed class OrderPreparationService(IOrdersDbContext db, IOptionsMonitor<ShopSettings> shop, TimeProvider time)
{
    // So the first order is 100001: a number that is easy to say, and that does not tell a buyer that nobody has bought here before.
    private const long NumberBeforeTheFirst = 100_000;

    public async Task PrepareAsync()
    {
        await checkCurrencyAsync();
        // At each start and not by the migration, because "database clear" deletes these rows too.
        await createAsync(CounterNames.OrderNumber,
            async () => await db.Orders.MaxAsync(o => (long?)o.Number) ?? NumberBeforeTheFirst);
        // What happened at Stripe before the shop knew it cannot be about one of its orders.
        await createAsync(CounterNames.StripeListLive, () => Task.FromResult(time.GetUtcNow().ToUnixTimeSeconds()));
        await createAsync(CounterNames.StripeListTest, () => Task.FromResult(time.GetUtcNow().ToUnixTimeSeconds()));
    }

    // Prices have no currency, so with another one every product would suddenly cost 10 of something else, and a refund would pay back the
    // wrong amount. One order is enough: with this check, all of them have the same.
    private async Task checkCurrencyAsync()
    {
        var used = await db.Orders.OrderByDescending(o => o.Number).Select(o => o.Currency).FirstOrDefaultAsync();
        var currency = shop.CurrentValue.Currency;
        if (used != null && used != currency)
            throw new InvalidOperationException($"{ShopSettings.Section}:{nameof(ShopSettings.Currency)} is \"{currency}\", but the shop has "
                + $"orders in \"{used}\", and its prices are numbers without a currency. Set it back to \"{used}\".");
    }

    private async Task createAsync(string name, Func<Task<long>> findValue)
    {
        if (await existsAsync())
            return;
        var counter = new Counter { Name = name, Value = await findValue() };
        db.Counters.Add(counter);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Another server that starts at the same moment was faster?
            if (!await existsAsync())
                throw;
            db.Counters.Remove(counter); // it was never saved, so this only forgets it
        }

        Task<bool> existsAsync() => db.Counters.AnyAsync(c => c.Name == name);
    }
}
