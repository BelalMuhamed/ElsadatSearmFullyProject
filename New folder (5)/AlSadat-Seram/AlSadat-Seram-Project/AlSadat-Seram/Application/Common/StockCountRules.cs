namespace Application.Common;

/// <summary>The figures of one counted product.</summary>
/// <param name="Book">The balance when the count started.</param>
/// <param name="Counted">What was found; null = not counted yet.</param>
/// <param name="UnitCost">The cost the difference is valued at.</param>
public readonly record struct StockCountFigures(decimal Book, decimal? Counted, decimal UnitCost);

/// <summary>The totals above the count sheet (screen 34).</summary>
/// <param name="Matching">Counted lines without a difference.</param>
/// <param name="ShortItems">Lines below the book.</param>
/// <param name="ShortQuantity">How much is missing, as a positive number.</param>
/// <param name="ShortValue">Its value at cost, zero or negative.</param>
/// <param name="OverItems">Lines above the book.</param>
/// <param name="OverQuantity">How much is over.</param>
/// <param name="OverValue">Its value at cost, zero or positive.</param>
public readonly record struct StockCountTotals(
    int Matching, int ShortItems, decimal ShortQuantity, decimal ShortValue, int OverItems, decimal OverQuantity, decimal OverValue)
{
    /// <summary>What the count changes in the inventory's value.</summary>
    public decimal NetValue => ShortValue + OverValue;
}

/// <summary>Difference = counted − book, valued at the line's cost (contract M4 §1.9, D127).</summary>
public static class StockCountRules
{
    private const int MoneyDecimals = 2;

    /// <summary>Counted − book; null when not counted yet.</summary>
    public static decimal? Difference(StockCountFigures line) => line.Counted - line.Book;

    /// <summary>The difference's value in pounds and piastres, rounded like SQL's <c>ROUND</c>; null when not counted yet.</summary>
    public static decimal? DifferenceValue(StockCountFigures line)
        => Difference(line) is { } difference
            ? decimal.Round(difference * line.UnitCost, MoneyDecimals, MidpointRounding.AwayFromZero)
            : null;

    /// <summary>The totals; a value is the sum of the rounded line values, so screen, report and entry agree.</summary>
    public static StockCountTotals Totals(IEnumerable<StockCountFigures> lines)
    {
        var totals = default(StockCountTotals);
        foreach (var line in lines)
        {
            if (Difference(line) is not { } difference)
                continue;

            var value = DifferenceValue(line) ?? 0;
            totals = difference switch
            {
                0 => totals with { Matching = totals.Matching + 1 },
                < 0 => totals with
                {
                    ShortItems = totals.ShortItems + 1,
                    ShortQuantity = totals.ShortQuantity - difference,
                    ShortValue = totals.ShortValue + value
                },
                _ => totals with
                {
                    OverItems = totals.OverItems + 1,
                    OverQuantity = totals.OverQuantity + difference,
                    OverValue = totals.OverValue + value
                }
            };
        }

        return totals;
    }
}
