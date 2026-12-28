using LetsShop.Common.Services.Saving;
using LetsShop.Common.Settings;
using LetsShop.Tests.Harness;
using Microsoft.EntityFrameworkCore;

namespace LetsShop.Tests.Database;

[TestFixtureSource(typeof(TestEngines), nameof(TestEngines.All))]
[Parallelizable(ParallelScope.Self)]
public sealed class UniqueRowsTests(InternalDbType type)
{
    private TestEngineDatabase _database = null!;

    [OneTimeSetUp]
    public async Task Start()
    {
        _database = new(type);
        await _database.MigrateAsync();
    }

    [OneTimeTearDown]
    public ValueTask Stop() => _database?.DisposeAsync() ?? default; // null when this engine is left out

    [Test]
    public async Task Of_two_who_wait_for_a_third_one_that_gives_up_one_saves_the_row()
    {
        for (var round = 0; round < 5; round++)
        {
            var job = $"round {round}";
            await using var third = _database.Open();
            await using var transaction = await third.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
            third.JobRuns.Add(new() { Job = job, LastClaim = TestRows.Now });
            await third.SaveChangesAsync();
            var saved = Enumerable.Range(0, 2).Select(_ => Task.Run(() => trySaveAsync(job))).ToArray();
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            Assert.That(saved.Any(s => s.IsCompleted), Is.False, "nobody waited for the third one");
            await transaction.RollbackAsync();
            Assert.That(await Task.WhenAll(saved), Is.EquivalentTo(new[] { true, false }));
        }
    }

    [Test]
    public async Task Another_error_is_not_taken_for_a_row_of_somebody_else()
    {
        await using var db = _database.Open();
        var wrong = TestRows.DeliveryMethod();
        wrong.Price = -1;
        db.DeliveryMethods.Add(wrong);
        Assert.That(() => db.TrySaveAsync(() => Task.FromResult(false), default), Throws.TypeOf<DbUpdateException>());
    }

    private async Task<bool> trySaveAsync(string job)
    {
        await using var db = _database.Open();
        db.JobRuns.Add(new() { Job = job, LastClaim = TestRows.Now });
        return await db.TrySaveAsync(() => db.JobRuns.AnyAsync(r => r.Job == job), default);
    }
}
