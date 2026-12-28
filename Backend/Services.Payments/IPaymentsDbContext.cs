using CommonLibraries;
using LetsShop.Services.Payments.Models.Disputes;
using LetsShop.Services.Payments.Models.Events;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Services.Payments;

/// <summary>The tables of what Stripe tells the shop. Refunds are with the orders.</summary>
public interface IPaymentsDbContext : IDbContext
{
    DbSet<Dispute> Disputes { get; }

    DbSet<StripeEvent> StripeEvents { get; }
}
