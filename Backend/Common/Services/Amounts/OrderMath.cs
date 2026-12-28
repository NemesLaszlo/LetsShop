namespace LetsShop.Common.Services.Amounts;

/// <summary>The only place that adds up money. An amount that is too large is an error and never becomes a wrong number.</summary>
public static class OrderMath
{
    /// <summary>The highest total. Stripe takes amounts of at most eight digits: https://docs.stripe.com/api/payment_intents/create.</summary>
    public const long MaxTotal = 99_999_999;

    /// <summary>What a line costs.</summary>
    /// <exception cref="OverflowException">The result is too large.</exception>
    public static long LineTotal(long unitPrice, int quantity) => checked(unitPrice * quantity);

    /// <summary>What all lines cost.</summary>
    /// <exception cref="OverflowException">The result is too large.</exception>
    public static long Subtotal(IEnumerable<(long UnitPrice, int Quantity)> lines) =>
        lines.Aggregate(0L, (sum, line) => checked(sum + LineTotal(line.UnitPrice, line.Quantity)));

    /// <summary>What an order costs.</summary>
    /// <exception cref="OverflowException">The result is more than <see cref="MaxTotal"/>.</exception>
    public static long Total(long subtotal, long deliveryPrice)
    {
        var total = checked(subtotal + deliveryPrice);
        return total <= MaxTotal ? total : throw new OverflowException($"The total is more than {MaxTotal}.");
    }
}
