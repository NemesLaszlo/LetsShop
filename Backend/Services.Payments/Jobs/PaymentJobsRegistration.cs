using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Payments.Jobs;

internal static class PaymentJobsRegistration
{
    /// <summary>Registers the jobs that find what neither the browser nor an event of Stripe told the shop.</summary>
    public static IServiceCollection AddPaymentJobs(this IServiceCollection services) => services;
}
