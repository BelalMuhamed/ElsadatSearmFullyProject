using Domain.Enums;

namespace Application.Common;

/// <summary>A purchase line as typed.</summary>
public sealed record PurchaseLineInput(decimal Quantity, decimal UnitPrice, DiscountType? DiscountType = null, decimal? DiscountValue = null);

/// <summary>A purchase line's amounts.</summary>
/// <param name="DiscountAmount">The line discount in money.</param>
/// <param name="LineTotal">After the line discount.</param>
/// <param name="NetAmount">After its share of the invoice discount, before VAT.</param>
public sealed record PurchaseLineAmounts(decimal DiscountAmount, decimal LineTotal, decimal NetAmount);

/// <summary>
/// The amounts of a purchase invoice (contract M6 §1.4). Pure: the draft, the preview and the confirmation all
/// use it, so they can't differ. Money rounds half away from zero, to two decimals.
/// </summary>
public sealed record PurchaseTotals(
    IReadOnlyList<PurchaseLineAmounts> Lines,
    decimal LinesTotal,
    decimal DiscountAmount,
    decimal NetAmount,
    decimal VatAmount,
    decimal TotalAmount)
{
    /// <summary>Decimals of a money amount.</summary>
    public const int MoneyDecimals = 2;

    /// <summary>Decimals of a unit cost.</summary>
    public const int UnitCostDecimals = 4;

    /// <summary>The highest unit price a line accepts.</summary>
    public const decimal MaxUnitPrice = 9_999_999.99m;

    /// <summary>The highest total of the lines; everything computed from it fits its column.</summary>
    public const decimal MaxLinesTotal = 999_999_999_999.99m;

    private const decimal Hundred = 100m;
    private const decimal Piaster = 0.01m;

    /// <summary>Computes every amount. The input must have passed <see cref="PurchaseDraftRules.Errors"/>.</summary>
    /// <param name="lines">The lines as typed.</param>
    /// <param name="discountType">The invoice discount's type; null = none.</param>
    /// <param name="discountValue">The invoice discount as typed.</param>
    /// <param name="vatRate">0–100.</param>
    public static PurchaseTotals Calculate(
        IReadOnlyList<PurchaseLineInput> lines, DiscountType? discountType, decimal? discountValue, decimal vatRate)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var discounts = lines.Select(l => DiscountOf(Gross(l), l.DiscountType, l.DiscountValue)).ToList();
        var totals = lines.Select((l, i) => Gross(l) - discounts[i]).ToList();

        var linesTotal = totals.Sum();
        var discount = DiscountOf(linesTotal, discountType, discountValue);
        var net = linesTotal - discount;
        var vat = Round(net * vatRate / Hundred);
        var shares = Share(net, totals);

        return new PurchaseTotals(
            totals.Select((total, i) => new PurchaseLineAmounts(discounts[i], total, shares[i])).ToList(),
            linesTotal, discount, net, vat, net + vat);
    }

    /// <summary>The lines after their own discounts. Safe for any accepted quantity and price, so it is what <see cref="MaxLinesTotal"/> is checked on.</summary>
    public static decimal SumOfLines(IEnumerable<PurchaseLineInput> lines)
        => lines.Sum(l => Gross(l) - DiscountOf(Gross(l), l.DiscountType, l.DiscountValue));

    /// <summary>Quantity × price.</summary>
    public static decimal Gross(PurchaseLineInput line) => Round(line.Quantity * line.UnitPrice);

    /// <summary>True for a percent over 100, or an amount over what it is taken from.</summary>
    public static bool IsDiscountTooBig(decimal amount, DiscountType? type, decimal? value) => type switch
    {
        DiscountType.Percent => value > Hundred,
        DiscountType.Amount => value > amount,
        _ => false
    };

    /// <summary>What one unit costs the stock: the line's net over its quantity.</summary>
    public static decimal UnitCost(decimal netAmount, decimal quantity)
        => decimal.Round(netAmount / quantity, UnitCostDecimals, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Splits <paramref name="amount"/> by <paramref name="weights"/> so the parts add up to it exactly: each part
    /// is rounded down, then the piasters left go one each to the parts that lost the most. No part is ever
    /// negative or more than a piaster away from its exact share.
    /// </summary>
    public static IReadOnlyList<decimal> Share(decimal amount, IReadOnlyList<decimal> weights)
    {
        ArgumentNullException.ThrowIfNull(weights);
        var total = weights.Sum();
        if (total == 0m)
            return weights.Select(_ => 0m).ToList();

        var exact = weights.Select(w => amount * w / total).ToList();
        var parts = exact.Select(share => decimal.Round(share, MoneyDecimals, MidpointRounding.ToZero)).ToArray();
        var left = (int)((amount - parts.Sum()) / Piaster);
        foreach (var index in Enumerable.Range(0, parts.Length)
                     .OrderByDescending(i => exact[i] - parts[i]).ThenByDescending(i => weights[i]).ThenBy(i => i).Take(left))
            parts[index] += Piaster;
        return parts;
    }

    private static decimal DiscountOf(decimal amount, DiscountType? type, decimal? value) => type switch
    {
        DiscountType.Percent => Round(amount * (value ?? 0m) / Hundred),
        DiscountType.Amount => value ?? 0m,
        _ => 0m
    };

    private static decimal Round(decimal amount) => decimal.Round(amount, MoneyDecimals, MidpointRounding.AwayFromZero);
}
