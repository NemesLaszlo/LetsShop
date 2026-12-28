using LetsShop.Common.Services.Payments;

namespace LetsShop.Services.Orders.Services.States;

/// <summary>Why and by whom an unpaid order is canceled.</summary>
/// <param name="Reason">Why.</param>
/// <param name="PaymentIntentId">The payment that the order had when Stripe was asked. Null when it had none, so that nobody was asked.</param>
/// <param name="AdministratorId">The account, with the reason <see cref="CancelReason.Administrator"/>.</param>
/// <param name="HasPaidOtherAmount">
/// Stripe received another amount than the total. The buyer then gets no mail that the order was not paid: they did pay something.
/// </param>
public sealed record OrderCancellation(CancelReason Reason, string? PaymentIntentId, Guid? AdministratorId = null, bool HasPaidOtherAmount = false);
