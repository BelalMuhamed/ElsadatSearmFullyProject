using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Count differences and their values (contract M4 §1.9): counted − book, at the line's cost.</summary>
public class StockCountRulesTests
{
    [Fact]
    public void An_uncounted_line_has_no_difference()
    {
        var line = new StockCountFigures(60, null, 10);

        Assert.Null(StockCountRules.Difference(line));
        Assert.Null(StockCountRules.DifferenceValue(line));
        Assert.Equal(default, StockCountRules.Totals([line]));
    }

    [Theory]
    [InlineData("140", "138", "460", "-2", "-920")]
    [InlineData("45", "46", "410", "1", "410")]
    [InlineData("18", "18", "77", "0", "0")]
    [InlineData("0", "2.5", "33.3333", "2.5", "83.33")]
    [InlineData("1", "0", "0.125", "-1", "-0.13")] // away from zero, like SQL's ROUND
    public void Difference_is_counted_minus_book_at_cost(string book, string counted, string cost, string difference, string value)
    {
        var line = new StockCountFigures(D(book), D(counted), D(cost));

        Assert.Equal(D(difference), StockCountRules.Difference(line));
        Assert.Equal(D(value), StockCountRules.DifferenceValue(line));
    }

    [Fact]
    public void Totals_split_short_and_over()
    {
        var totals = StockCountRules.Totals(
        [
            new(60, 60, 5), new(140, 138, 460), new(45, 46, 410), new(210, 205, 83.2m), new(8, null, 1)
        ]);

        Assert.Equal(new StockCountTotals(1, 2, 7, -1336, 1, 1, 410), totals);
        Assert.Equal(-926, totals.NetValue);
    }

    private static decimal D(string text) => decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
}
