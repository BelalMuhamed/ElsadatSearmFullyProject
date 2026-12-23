using Application.Common;
using Xunit;

namespace Application.UnitTests.Purchases;

public class PurchaseReturningTests
{
    private static ReturnableLine Line(int id, decimal quantity, decimal net, decimal returned = 0, decimal returnedNet = 0, int productId = 7)
        => new(id, productId, quantity, net, returned, returnedNet);

    [Fact]
    public void The_contract_example_adds_up() // contract M6 §1.8
    {
        var result = PurchaseReturning.Calculate([Line(1, 40, 25_600m)], new(25_600m, 3_584m, 0, 0), [new(1, 1, 6)]);
        var costs = result.Costs(new Dictionary<(int, int), decimal> { [(1, 7)] = 632m });

        Assert.Equal((3_840m, 537.60m, 4_377.60m), (result.NetAmount, result.VatAmount, result.TotalAmount));
        Assert.Equal([new WarehouseCost(1, 3_792m)], costs);
        Assert.Equal(48m, result.NetAmount - costs.Sum(c => c.Amount));
    }

    [Fact]
    public void Returning_one_by_one_gives_back_the_invoice_to_the_piaster()
    {
        decimal quantity = 0, net = 0, vat = 0;
        for (var i = 0; i < 7; i++)
        {
            var part = PurchaseReturning.Calculate([Line(1, 7, 100m, quantity, net)], new(100m, 14m, net, vat), [new(1, 1, 1)]);
            Assert.True(part.NetAmount >= 0 && part.VatAmount >= 0);
            (quantity, net, vat) = (quantity + 1, net + part.NetAmount, vat + part.VatAmount);
        }

        Assert.Equal((100m, 14m), (net, vat));
    }

    [Fact]
    public void Rounding_up_never_takes_more_than_the_invoice()
    {
        // Every tenth of 0.05 rounds up to a piaster: the first five take it all, and none is left.
        decimal net = 0;
        for (var i = 0; i < 10; i++)
        {
            var part = PurchaseReturning.Calculate([Line(1, 10, 0.05m, i, net)], new(0.05m, 0.01m, net, 0), [new(1, 1, 1)]);
            Assert.True(part.NetAmount >= 0);
            net += part.NetAmount;
        }
        Assert.Equal(0.05m, net);
    }

    [Fact]
    public void A_line_from_two_warehouses_keeps_its_value()
    {
        var result = PurchaseReturning.Calculate([Line(1, 3, 10m)], new(10m, 0m, 0, 0), [new(1, 2, 1), new(1, 1, 1), new(1, 2, 1)]);

        Assert.Equal([(1, 1m), (2, 2m)], result.Shares.Select(s => (s.WarehouseId, s.Quantity)));
        Assert.Equal(10m, result.NetAmount);
    }

    [Fact]
    public void Free_goods_are_worth_nothing_but_still_cost_the_stock()
    {
        var result = PurchaseReturning.Calculate([Line(1, 5, 0m), Line(2, 5, 50m)], new(50m, 7m, 0, 0), [new(1, 1, 5)]);

        Assert.Equal((0m, 0m), (result.NetAmount, result.VatAmount));
        Assert.Equal(45m, result.Costs(new Dictionary<(int, int), decimal> { [(1, 7)] = 9m })[0].Amount);
    }

    [Fact]
    public void Problems_name_their_line()
    {
        ReturnableLine[] lines = [Line(1, 10, 100m, returned: 4, returnedNet: 40m), Line(2, 5, 50m)];

        Assert.Null(PurchaseReturning.ProblemOf(lines, [new(1, 1, 4), new(1, 2, 2)]));
        Assert.Equal((ReturnProblem.TooMuch, 1), PurchaseReturning.ProblemOf(lines, [new(1, 1, 4), new(1, 2, 2.001m)]));
        Assert.Equal((ReturnProblem.UnknownLine, 9), PurchaseReturning.ProblemOf(lines, [new(9, 1, 1)]));
        Assert.Equal((ReturnProblem.InvalidQuantity, 2), PurchaseReturning.ProblemOf(lines, [new(2, 1, 0)]));
        Assert.Equal((ReturnProblem.InvalidQuantity, 2), PurchaseReturning.ProblemOf(lines, [new(2, 1, 1.0001m)]));
    }
}
