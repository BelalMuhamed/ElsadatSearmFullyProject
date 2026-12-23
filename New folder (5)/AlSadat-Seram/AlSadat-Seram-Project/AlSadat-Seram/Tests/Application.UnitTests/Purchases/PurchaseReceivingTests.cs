using Application.Common;
using Xunit;

namespace Application.UnitTests.Purchases;

/// <summary>Unit tests for <see cref="PurchaseReceiving"/> (contract M6 §1.5, D169) — pure, no DB.</summary>
public class PurchaseReceivingTests
{
    private const int Sadat = 6;
    private const int Cairo = 7;

    private static readonly ReceivableLine Mixer = new(1, 50, 10m, 1000m);
    private static readonly ReceivableLine Basin = new(2, 51, 3m, 100m);

    [Fact]
    public void A_split_within_the_lines_has_no_problem()
        => Assert.Null(PurchaseReceiving.ProblemOf([Mixer, Basin], [new(1, Sadat, 6m), new(1, Cairo, 4m), new(2, Sadat, 1m)]));

    [Fact]
    public void An_empty_split_has_no_problem()
        => Assert.Null(PurchaseReceiving.ProblemOf([Mixer], []));

    [Fact]
    public void More_than_the_line_over_two_warehouses_is_over_allocated()
        => Assert.Equal((ReceivingProblem.OverAllocated, 1), PurchaseReceiving.ProblemOf([Mixer, Basin], [new(1, Sadat, 6m), new(1, Cairo, 4.001m)]));

    [Fact]
    public void A_line_of_another_version_is_unknown()
        => Assert.Equal((ReceivingProblem.UnknownLine, 9), PurchaseReceiving.ProblemOf([Mixer], [new(9, Sadat, 1m)]));

    [Theory]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(1.0001d)]
    public void A_bad_quantity_is_refused(double quantity)
        => Assert.Equal((ReceivingProblem.InvalidQuantity, 1), PurchaseReceiving.ProblemOf([Mixer], [new(1, Sadat, (decimal)quantity)]));

    [Fact]
    public void The_amounts_of_a_full_split_add_up_to_the_net_amount()
    {
        // 100 over 1 + 1 + 1: a piaster is left and must not be lost.
        var costed = PurchaseReceiving.Cost([Basin], [new(2, 8, 1m), new(2, Sadat, 1m), new(2, Cairo, 1m)]);

        Assert.Equal(100m, costed.Sum(c => c.Amount));
        Assert.Equal([Sadat, Cairo, 8], costed.Select(c => c.WarehouseId));
        Assert.All(costed, c => Assert.Equal(33.3333m, c.UnitCost));
    }

    [Fact]
    public void A_partial_split_leaves_the_rest_of_the_amount_out()
        => Assert.Equal(600m, Assert.Single(PurchaseReceiving.Cost([Mixer], [new(1, Sadat, 6m)])).Amount);

    [Fact]
    public void The_same_warehouse_twice_on_a_line_is_one_receipt()
        => Assert.Equal(5m, Assert.Single(PurchaseReceiving.Cost([Mixer], [new(1, Sadat, 2m), new(1, Sadat, 3m)])).Quantity);

    [Fact]
    public void A_free_line_costs_nothing()
    {
        var receipt = Assert.Single(PurchaseReceiving.Cost([new(3, 52, 2m, 0m)], [new(3, Sadat, 2m)]));

        Assert.Equal((0m, 0m), (receipt.UnitCost, receipt.Amount));
    }
}
