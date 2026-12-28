using LetsShop.Common.Services.Mail;
using LetsShop.Database;
using LetsShop.Services.Email.Services.Outbox;
using LetsShop.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Harness;

/// <summary>Mails about orders, written as the features of the shop write them.</summary>
public static class TestMails
{
    /// <summary>What a server needs to send mails to this one.</summary>
    public static (string, string)[] SettingsFor(SmtpStandIn smtp) =>
    [
        ("EmailSettings:SmtpHost", "127.0.0.1"), ("EmailSettings:SmtpPort", $"{smtp.Port}"), ("EmailSettings:FromEmail", "no-reply@example.com"),
        ("HttpSettings:PublicUrl", "https://shop.example.com"), ("ShopSettings:SellerEmail", "orders@example.com")
    ];

    /// <summary>Two products over 26.98, to be shipped to Ada.</summary>
    public static OrderMail Order(long number = 100_001, bool isDemo = false) => new()
    {
        Id = Guid.CreateVersion7(),
        Number = number,
        BuyerEmail = "ada@example.com",
        Currency = "usd",
        Items = [new("Warm Gloves", 2, 2198), new("Hat <\"M&M\">", 1, 0)],
        Subtotal = 2198,
        DeliveryPrice = 500,
        Total = 2698,
        DeliveryMethod = "Standard",
        DeliveryTime = "3 to 5 days",
        ShipTo = ["Ada Example", "1 Main Street", "Springfield, IL 62701", "US"],
        IsDemo = isDemo
    };

    /// <summary>Writes mails in a transaction, as a change of an order does.</summary>
    public static async Task WriteAsync(TestApp server, Func<IShopMailService, Task> write, bool isCommitted = true)
    {
        await using var scope = server.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await write(scope.ServiceProvider.GetRequiredService<IShopMailService>());
        if (isCommitted)
            await transaction.CommitAsync();
    }

    /// <summary>One run of the job.</summary>
    public static async Task SendAsync(TestApp server)
    {
        await using var scope = server.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IOutboxSender>().SendWaitingAsync(CancellationToken.None);
    }
}
