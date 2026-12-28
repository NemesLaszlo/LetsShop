using CommonLibraries;
using LetsShop.Common;
using LetsShop.Common.Services.Accounts;
using LetsShop.Common.Services.Payments;
using LetsShop.Common.Settings;
using LetsShop.Services.Baskets;
using LetsShop.Services.Orders.Models.Addresses.DTOs;
using LetsShop.Services.Orders.Models.Orders;
using LetsShop.Services.Orders.Models.Orders.DTOs;
using LetsShop.Services.Orders.Services.Addresses;
using LetsShop.Services.Orders.Services.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LetsShop.Services.Orders.Services.Checkout;

/// <summary>Everything around a new order that is not in its transaction, which is in <see cref="OrderPlacementService"/>.</summary>
internal sealed class CheckoutService(IOrdersDbContext db, IBasketDbContext baskets, OrderPlacementService placement, IOrderService orders,
    IPaymentModeService mode, IOrderPaymentService payments, IAccountNameService names, IOptionsMonitor<ShopSettings> settings) : ICheckoutService
{
    // How often unpaid orders are canceled. More than once only when another tab places one in between, each time.
    private const int MostRounds = 3;

    public async Task<OrderDTO> PlaceAsync(Guid accountId, CreateOrderDTO input, CancellationToken cancelToken)
    {
        if (mode.Mode == PaymentMode.NotConfigured)
            throw Errors.PaymentsNotConfigured();
        if (await findPlacedAsync(accountId, input, cancelToken) is { } placed)
            return placed;
        try
        {
            return await orders.GetAsync(accountId, await placeAsync(accountId, input, cancelToken), cancelToken);
        }
        catch (Exception refusal) when (refusal is AppException or DbUpdateException)
        {
            // The same checkout can arrive twice at the same moment, and the slower request finds an empty basket. Its customer has an
            // order all the same, so that is the answer.
            if (await findPlacedAsync(accountId, input, cancelToken) is { } meanwhile)
                return meanwhile;
            throw;
        }
    }

    /// <summary>The order that this checkout has already. Null when there is none.</summary>
    /// <exception cref="AppException">It was paid or canceled, or it has another total than the page shows now.</exception>
    private async Task<OrderDTO?> findPlacedAsync(Guid accountId, CreateOrderDTO input, CancellationToken cancelToken)
    {
        var placed = await db.Orders.Where(o => o.AccountId == accountId && o.CheckoutId == input.CheckoutId)
            .Select(o => new { o.Id, o.Status, o.Total }).SingleOrDefaultAsync(cancelToken);
        if (placed == null)
            return null;
        if (placed.Status != OrderStatus.PendingPayment || placed.Total != input.ExpectedTotal)
            throw Errors.CheckoutUsed();
        return await orders.GetAsync(accountId, placed.Id, cancelToken);
    }

    private async Task<Guid> placeAsync(Guid accountId, CreateOrderDTO input, CancellationToken cancelToken)
    {
        if (!await baskets.Baskets.AnyAsync(b => b.AccountId == accountId && b.Items.Any(), cancelToken))
            throw Errors.BasketEmpty();
        var address = await findAddressAsync(accountId, input, cancelToken);
        var order = new NewOrder(accountId, await findBuyerNameAsync(accountId, address, cancelToken), address, input);
        var staying = new HashSet<Guid>();
        for (var round = 0; ; round++)
        {
            var (orderId, unpaid) = await placement.TryPlaceAsync(order, staying, cancelToken);
            if (orderId is { } id)
                return id;
            if (round == MostRounds)
                throw Errors.CheckoutBusy();
            // Outside the transaction: Stripe is asked, which can take seconds, and everybody else would wait for the rows meanwhile.
            foreach (var other in unpaid)
                if (await payments.CloseUnpaidAsync(other, CancelReason.NewCheckout, null, cancelToken)
                    is CloseResult.PaymentInProgress or CloseResult.OtherMode)
                    staying.Add(other);
        }
    }

    private async Task<PostalAddressDTO> findAddressAsync(Guid accountId, CreateOrderDTO input, CancellationToken cancelToken)
    {
        if (input.AddressId == null == (input.Address == null))
            throw Errors.InvalidInput("Send either the id of a saved address or a new address.");
        var address = input.Address?.Tidy()
            ?? (await db.Addresses.AsNoTracking().SingleOrDefaultAsync(a => a.Id == input.AddressId && a.AccountId == accountId, cancelToken))?.ToDto()
            ?? throw Errors.AddressNotFound();
        return settings.CurrentValue.ShipsTo(address.Country) ? address : throw Errors.CountryNotServed();
    }

    // The order keeps the name, because it outlives the account.
    private async Task<string> findBuyerNameAsync(Guid accountId, PostalAddressDTO address, CancellationToken cancelToken)
    {
        var name = (await names.GetNamesAsync([accountId], cancelToken)).GetValueOrDefault(accountId) ?? $"{address.FirstName} {address.LastName}";
        return name.Length <= Order.BuyerNameLength ? name : name[..Order.BuyerNameLength];
    }
}
