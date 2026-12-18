using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>The matrix's totals and hints (contract M4 §2.4) and the average cost (§1.7).</summary>
public class StockMatrixRulesTests
{
    [Fact]
    public void A_product_stocked_nowhere_has_no_total()
        => Assert.Equal(new StockMatrixTotal(null, 0, StockLevel.NotStocked, null), StockMatrixRules.Total([null, null], 20));

    [Fact]
    public void The_minimum_counts_only_the_warehouses_that_stock_it()
        => Assert.Equal(new StockMatrixTotal(66, 60, StockLevel.Near, StockHint.Misdistributed), StockMatrixRules.Total([32, 0, 34, null], 20));

    [Fact]
    public void A_short_total_needs_a_purchase_even_when_one_warehouse_is_fine()
        => Assert.Equal(new StockMatrixTotal(66, 80, StockLevel.Critical, StockHint.NeedsPurchase), StockMatrixRules.Total([32, 0, 24, 10], 20));

    [Fact]
    public void Enough_everywhere_has_no_hint()
        => Assert.Equal(new StockMatrixTotal(100, 40, StockLevel.Safe, null), StockMatrixRules.Total([50, 50], 20));

    [Fact]
    public void Without_a_minimum_only_running_out_matters()
        => Assert.Equal(new StockMatrixTotal(5, 0, StockLevel.Safe, StockHint.Misdistributed), StockMatrixRules.Total([5, 0], 0));

    [Fact]
    public void Average_cost_is_weighted_and_starts_at_the_first_cost()
    {
        Assert.Equal(125, StockMovementCalculator.AverageCostAfter(10, 100, 10, 150));
        Assert.Equal(50, StockMovementCalculator.AverageCostAfter(0, 999, 2, 50));
    }
}
