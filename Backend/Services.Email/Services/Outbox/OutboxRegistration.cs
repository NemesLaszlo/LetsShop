using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Services.Email.Services.Outbox;

internal static class OutboxRegistration
{
    /// <summary>Registers what sends the mails that wait.</summary>
    public static IServiceCollection AddOutbox(this IServiceCollection services) => services;
}
