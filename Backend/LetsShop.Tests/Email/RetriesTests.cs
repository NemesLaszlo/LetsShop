using LetsShop.Common.Services.Amounts;
using LetsShop.Common.Services.Maintenance;

namespace LetsShop.Tests.Email;

[Parallelizable(ParallelScope.All)]
public sealed class RetriesTests
{
    [Test]
    public void The_waits_double_up_to_an_hour() =>
        Assert.That(Enumerable.Range(1, 9).Select(failed => Retries.WaitAfter(failed).TotalMinutes), Is.EqualTo(new[] { 1, 2, 4, 8, 16, 32, 60, 60, 60 }));

    [TestCase(1099, "usd", "10.99 USD")]
    [TestCase(5, "eur", "0.05 EUR")]
    [TestCase(123456789, "usd", "1,234,567.89 USD")]
    [TestCase(1099, "jpy", "1,099 JPY")]
    public void An_amount_is_written_with_the_digits_of_its_currency(long amount, string currency, string text) =>
        Assert.That(Money.Format(amount, currency), Is.EqualTo(text));
}
