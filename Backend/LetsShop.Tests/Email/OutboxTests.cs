using System.Collections.Concurrent;
using LetsShop.Common.Services.Maintenance;
using LetsShop.Common.Services.Orders;
using LetsShop.Database;
using LetsShop.Services.App.Settings;
using LetsShop.Services.Email.Models;
using LetsShop.Services.Email.Services;
using LetsShop.Services.Email.Services.Outbox;
using LetsShop.Services.Email.Settings;
using LetsShop.Tests.Harness;
using LetsShop.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LetsShop.Tests.Email;

/// <summary>The mails that wait, on each engine and with two servers. The jobs are off: the tests say when a server sends.</summary>
[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
[Parallelizable(ParallelScope.Self)]
public sealed class OutboxTests : IAsyncDisposable
{
    private readonly TestClock _clock = new(TestRows.Now);
    private readonly ConcurrentQueue<string> _log = new();
    private readonly SmtpStandIn _smtp = new();
    private readonly TestShop _shop;

    public OutboxTests(DbType type) => _shop = new TestShop(type, TestMails.SettingsFor(_smtp))
    {
        AddServices = services =>
        {
            services.AddSingleton<TimeProvider>(_clock).AddSingleton<ILoggerFactory>(new ListLoggerFactory(_log));
            services.Configure<SendEmailsJobSettings>(job => job.Enabled = false).Configure<CleanUpJobSettings>(job => job.Enabled = false);
            services.AddScoped<IOrderAttentionService, AttentionInTheDatabase>();
            _addServices(services);
        }
    };

    private Action<IServiceCollection> _addServices = _ => { };

    [TearDown]
    public async Task Stop() => await DisposeAsync();

    public async ValueTask DisposeAsync()
    {
        await _shop.DisposeAsync();
        _smtp.Dispose();
    }

    [Test]
    public async Task Only_the_mail_of_a_change_that_was_saved_is_sent()
    {
        var server = _shop.StartServer();
        await TestMails.WriteAsync(server, mails => mails.AddOrderPaidAsync(TestMails.Order(1), default), isCommitted: false);
        await TestMails.WriteAsync(server, mails => mails.AddOrderPaidAsync(TestMails.Order(2), default));
        Assert.That(_smtp.Mails, Is.Empty);
        await TestMails.SendAsync(server);
        await TestMails.SendAsync(server);
        Assert.That(subjectsSent(), Is.EqualTo(new[] { "Order 2 is paid" }));
        var row = (await rowsAsync()).Single();
        Assert.That((row.SentAt, row.Body, row.ClaimedUntil, row.Attempts), Is.EqualTo((_clock.Now.UtcDateTime, (EmailBody?)null, (DateTime?)null, 0)));
    }

    [Test]
    public async Task Two_servers_send_each_mail_once()
    {
        var (one, two) = (_shop.StartServer(), _shop.StartServer());
        await TestMails.WriteAsync(one, async mails =>
        {
            for (var number = 1; number <= 60; number++) // more than one batch
                await mails.AddOrderPaidAsync(TestMails.Order(number), default);
        });
        await Task.WhenAll(TestMails.SendAsync(one), TestMails.SendAsync(two));
        Assert.That(subjectsSent(), Is.EquivalentTo(Enumerable.Range(1, 60).Select(number => $"Order {number} is paid")));
    }

    [Test]
    public async Task A_mail_that_fails_is_tried_again_after_1_and_then_2_minutes()
    {
        var (one, two) = (_shop.StartServer(), _shop.StartServer());
        await TestMails.WriteAsync(one, mails => mails.AddOrderPaidAsync(TestMails.Order(), default));
        _smtp.RefuseRecipients = true;
        var tries = new List<int>();
        foreach (var seconds in new[] { 0, 59, 1, 119, 1 })
        {
            _clock.Now += TimeSpan.FromSeconds(seconds);
            await TestMails.SendAsync(one);
            await TestMails.SendAsync(two);
            tries.Add(_smtp.Commands.Count(command => command.StartsWith("RCPT", StringComparison.Ordinal)));
        }
        Assert.That(tries, Is.EqualTo(new[] { 1, 1, 2, 2, 3 }));
        Assert.That((await rowsAsync()).Single().Attempts, Is.EqualTo(3));
        Assert.That(_log, Has.Some.Contains("<(the address)> is unknown").And.None.Contains("ada@example.com"));

        _smtp.RefuseRecipients = false;
        _clock.Now += TimeSpan.FromMinutes(4);
        await TestMails.SendAsync(two);
        Assert.That(_smtp.Mails, Has.Count.EqualTo(1));
    }

    [TestCase(OutboxSender.Claimed, 1)]
    [TestCase(OutboxSender.Sent, 2)] // nobody can know that it was sent
    public async Task Another_server_takes_over_after_5_minutes(string died, int mails)
    {
        var (dying, other) = (_shop.StartServer(), _shop.StartServer());
        await TestMails.WriteAsync(other, service => service.AddOrderPaidAsync(TestMails.Order(), default));
        _shop.CrashPoints.DieAt(died);
        var dead = TestMails.SendAsync(dying);
        await _shop.CrashPoints.Reached.WaitAsync(TimeSpan.FromSeconds(30));
        _clock.Now += TimeSpan.FromSeconds(299);
        await TestMails.SendAsync(other);
        Assert.That(_smtp.Mails, Has.Count.EqualTo(mails - 1), "it may still be alive");
        _clock.Now += TimeSpan.FromSeconds(1);
        await TestMails.SendAsync(other);
        Assert.That(_smtp.Mails, Has.Count.EqualTo(mails));
        _shop.CrashPoints.Dispose();
        Assert.That(() => dead, Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task A_server_that_is_late_does_not_touch_the_claim_of_another()
    {
        var sender = new SlowSender();
        _addServices = services => services.AddSingleton<IEmailSender>(sender);
        var (late, other) = (_shop.StartServer(), _shop.StartServer());
        await TestMails.WriteAsync(late, mails => mails.AddOrderPaidAsync(TestMails.Order(), default));
        var first = TestMails.SendAsync(late);
        await sender.WaitForCallsAsync(1);
        _clock.Now += TimeSpan.FromMinutes(5);
        var second = TestMails.SendAsync(other);
        await sender.WaitForCallsAsync(2);
        sender.End(0, new IOException("The connection is gone."));
        await first;
        _clock.Now += TimeSpan.FromMinutes(2);
        await TestMails.SendAsync(late).WaitAsync(TimeSpan.FromSeconds(30)); // would call the sender a third time, and hang there
        sender.End(1, null);
        await second;
        Assert.That((await rowsAsync()).Single().SentAt, Is.EqualTo(_clock.Now.UtcDateTime));
    }

    [Test]
    public async Task After_3_days_a_mail_is_given_up_once_and_deleted_30_days_after_it_was_written()
    {
        var (one, two) = (_shop.StartServer(), _shop.StartServer());
        await TestMails.WriteAsync(one, async mails =>
        {
            for (var number = 1; number <= 20; number++)
                await mails.AddOrderPaidAsync(TestMails.Order(number), default);
            await mails.AddNewOrderToSellerAsync(TestMails.Order(99), default);
        });
        _clock.Now += TimeSpan.FromDays(3);
        await Task.WhenAll(TestMails.SendAsync(one), TestMails.SendAsync(two));

        // Only what the stand-in for the orders wrote now: one mail for each buyer who gets none, and none for the one to the seller.
        var expected = Enumerable.Range(1, 20).Select(number => $"The mail about \"Order {number} is paid\" could not be sent").ToArray();
        Assert.That(subjectsSent(), Is.EquivalentTo(expected));
        var rows = await rowsAsync();
        Assert.That(rows, Has.Length.EqualTo(41).And.All.Property(nameof(OutboxEmail.Body)).Null);
        Assert.That(rows.Count(row => row.SentAt == null), Is.EqualTo(21));
        var warnings = _log.Where(line => line.Contains("is given up")).ToArray();
        Assert.That(warnings, Has.Length.EqualTo(21).And.Unique);
        Assert.That(_log, Has.None.Contains("@example.com"));

        _clock.Now = TestRows.Now.AddDays(30);
        Assert.That(await cleanUpAsync(one), Is.Zero);
        _clock.Now += TimeSpan.FromSeconds(1);
        Assert.That(await cleanUpAsync(one), Is.EqualTo(21));
    }

    [Test]
    public async Task Two_servers_that_find_the_same_old_mail_give_it_up_once()
    {
        var bothFoundIt = new Meeting(2);
        _addServices = services => services.AddSingleton<ICrashPointService>(bothFoundIt);
        var (one, two) = (_shop.StartServer(), _shop.StartServer());
        await TestMails.WriteAsync(one, mails => mails.AddOrderPaidAsync(TestMails.Order(), default));
        _clock.Now += TimeSpan.FromDays(4);
        await Task.WhenAll(TestMails.SendAsync(one), TestMails.SendAsync(two)).WaitAsync(TimeSpan.FromSeconds(60));
        Assert.That(subjectsSent(), Is.EqualTo(new[] { "The mail about \"Order 100001 is paid\" could not be sent" }));
        Assert.That(_log, Has.One.Contains("is given up"));
    }

    [Test]
    public async Task An_order_that_cannot_be_marked_stops_no_other_mail()
    {
        var server = _shop.StartServer();
        await TestMails.WriteAsync(server, async mails =>
        {
            await mails.AddOrderPaidAsync(TestMails.Order(AttentionInTheDatabase.Broken), default);
            await mails.AddOrderPaidAsync(TestMails.Order(2), default);
        });
        _clock.Now += TimeSpan.FromDays(3);
        await TestMails.WriteAsync(server, mails => mails.AddOrderPaidAsync(TestMails.Order(3), default));
        await TestMails.SendAsync(server);
        Assert.That(subjectsSent(), Is.EquivalentTo(new[] { "The mail about \"Order 2 is paid\" could not be sent", "Order 3 is paid" }));
        Assert.That((await rowsAsync()).Single(row => row.Body != null).Subject, Is.EqualTo($"Order {AttentionInTheDatabase.Broken} is paid"));
        Assert.That(_log, Has.One.Contains("The next run tries it again"));
    }

    [Test]
    public async Task A_sent_mail_is_deleted_after_30_days_and_one_that_waits_is_not()
    {
        var server = _shop.StartServer();
        await TestMails.WriteAsync(server, mails => mails.AddOrderPaidAsync(TestMails.Order(1), default));
        await TestMails.SendAsync(server);
        await TestMails.WriteAsync(server, mails => mails.AddOrderPaidAsync(TestMails.Order(2), default));
        _clock.Now += TimeSpan.FromDays(29);
        Assert.That(await cleanUpAsync(server), Is.Zero);
        _clock.Now += TimeSpan.FromDays(2);
        Assert.That(await cleanUpAsync(server), Is.EqualTo(1));
        Assert.That((await rowsAsync()).Single().Subject, Is.EqualTo("Order 2 is paid"));
    }

    [Test]
    public async Task A_mail_has_no_limit_for_its_length()
    {
        var server = _shop.StartServer();
        var order = TestMails.Order() with { Items = [.. Enumerable.Range(1, 50).Select(_ => new Common.Services.Mail.OrderMailItem(new string('&', 100), 1, 0))] };
        await TestMails.WriteAsync(server, mails => mails.AddOrderPaidAsync(order, default));
        Assert.That((await rowsAsync()).Single().Body!.Html, Has.Length.GreaterThan(25_000));
    }

    private string[] subjectsSent() => [.. _smtp.Mails.Select(mail => mail.Split('\n').Single(line => line.StartsWith("Subject: ", StringComparison.Ordinal))[9..])];

    private async Task<OutboxEmail[]> rowsAsync()
    {
        await using var db = _shop.Database.Open();
        return await db.OutboxEmails.ToArrayAsync();
    }

    private static async Task<int> cleanUpAsync(TestApp server)
    {
        await using var scope = server.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetServices<ICleanUpService>().Single(part => part.Name == "mails").CleanUpAsync(default);
    }

    /// <summary>Tells the seller by mail, as the one of the orders does, so whatever it writes twice is sent twice.</summary>
    private sealed class AttentionInTheDatabase(AppDb db, TimeProvider time) : IOrderAttentionService
    {
        public const long Broken = 666;

        public async Task SetAsync(Guid orderId, string text, CancellationToken cancelToken)
        {
            db.OutboxEmails.Add(new()
            {
                ToAddress = "orders@example.com",
                Subject = text,
                Body = new("Look at it.", null),
                CreatedAt = time.GetUtcNow().UtcDateTime
            });
            await db.SaveChangesAsync(cancelToken);
            if (text.Contains($"Order {Broken} "))
                throw new InvalidOperationException("The order is broken.");
        }

        public Task SetOnceAsync(Guid orderId, string text, CancellationToken cancelToken) => throw new NotSupportedException();
    }

    /// <summary>Lets servers go on from the point before a mail is given up when all of them are there.</summary>
    private sealed class Meeting(int servers) : ICrashPointService
    {
        private readonly TaskCompletionSource _everybody = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrived;

        public Task ReachedAsync(string point)
        {
            if (point != OutboxSender.TooOld)
                return Task.CompletedTask;
            if (Interlocked.Increment(ref _arrived) == servers)
                _everybody.SetResult();
            return _everybody.Task;
        }
    }

    /// <summary>Sends for as long as the test says.</summary>
    private sealed class SlowSender : IEmailSender
    {
        private readonly TaskCompletionSource[] _ends = [new(), new(), new()];
        private int _calls;

        public bool IsEnabled => true;

        public async Task<bool> SendAsync(EmailMessage message, CancellationToken cancelToken)
        {
            await _ends[Interlocked.Increment(ref _calls) - 1].Task;
            return true;
        }

        public Task WaitForCallsAsync(int count) =>
            Task.Run(() => SpinWait.SpinUntil(() => Volatile.Read(ref _calls) >= count, 30_000)).ContinueWith(done => Assert.That(done.Result, Is.True));

        public void End(int call, Exception? failure)
        {
            if (failure == null)
                _ends[call].SetResult();
            else
                _ends[call].SetException(failure);
        }
    }
}
