using Application.Common;
using Domain.Enums;
using Xunit;

namespace Application.UnitTests.Purchases;

/// <summary>The amounts of a purchase invoice (contract M6 §1.4) — pure, no DB.</summary>
public class PurchaseTotalsTests
{
    private const decimal Vat = 14m;

    [Fact]
    public void Line_and_invoice_discounts_then_vat()
    {
        // 100 × 400 − 10% = 36,000; 10 × 50 − 100 = 400; invoice discount 1,400; VAT 14%.
        var totals = PurchaseTotals.Calculate(
            [new(100, 400, DiscountType.Percent, 10), new(10, 50, DiscountType.Amount, 100)],
            DiscountType.Amount, 1400, Vat);

        Assert.Equal((4000m, 36000m), (totals.Lines[0].DiscountAmount, totals.Lines[0].LineTotal));
        Assert.Equal((100m, 400m), (totals.Lines[1].DiscountAmount, totals.Lines[1].LineTotal));
        Assert.Equal((36400m, 1400m, 35000m, 4900m, 39900m),
            (totals.LinesTotal, totals.DiscountAmount, totals.NetAmount, totals.VatAmount, totals.TotalAmount));
        Assert.Equal(35000m, totals.Lines.Sum(l => l.NetAmount));
    }

    [Fact]
    public void Without_discounts_the_net_is_the_line_total()
    {
        var totals = PurchaseTotals.Calculate([new(2.5m, 10.01m)], null, null, 0);

        Assert.Equal(new PurchaseLineAmounts(0, 25.03m, 25.03m), totals.Lines[0]); // 25.025 rounds away from zero
        Assert.Equal((0m, 25.03m), (totals.VatAmount, totals.TotalAmount));
    }

    [Fact]
    public void A_free_line_costs_nothing()
    {
        var totals = PurchaseTotals.Calculate([new(10, 100), new(2, 0)], DiscountType.Percent, 5, Vat);

        Assert.Equal((950m, 0m), (totals.Lines[0].NetAmount, totals.Lines[1].NetAmount));
    }

    [Fact]
    public void A_hundred_percent_discount_leaves_zero()
        => Assert.Equal(0m, PurchaseTotals.Calculate([new(3, 7)], DiscountType.Percent, 100, Vat).TotalAmount);

    [Fact]
    public void Shares_add_up_to_the_amount()
    {
        Assert.Equal([33.34m, 33.33m, 33.33m], PurchaseTotals.Share(100, [1, 1, 1]));
        Assert.Equal([0m, 0m], PurchaseTotals.Share(0, [0, 0]));
        Assert.Empty(PurchaseTotals.Share(0, []));
    }

    [Fact]
    public void Shares_are_never_negative_nor_a_piaster_off()
    {
        // 500 lines of one piaster: rounding each to the nearest would add 2 pounds too many.
        var weights = Enumerable.Repeat(0.01m, 500).ToList();

        var shares = PurchaseTotals.Share(3, weights);

        Assert.Equal(3m, shares.Sum());
        Assert.All(shares, share => Assert.InRange(share, 0m, 0.01m));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Random_invoices_always_add_up(int seed)
    {
        var random = new Random(seed);
        for (var run = 0; run < 300; run++)
        {
            var lines = Enumerable.Range(0, random.Next(1, 40))
                .Select(_ => new PurchaseLineInput(random.Next(1, 100_000) / 1000m, random.Next(0, 1_000_000) / 100m, DiscountType.Percent, random.Next(0, 101)))
                .ToList();

            var totals = PurchaseTotals.Calculate(lines, DiscountType.Percent, random.Next(0, 101), Vat);

            Assert.Equal(totals.NetAmount, totals.Lines.Sum(l => l.NetAmount));
            Assert.Equal(totals.LinesTotal, totals.Lines.Sum(l => l.LineTotal));
            Assert.All(totals.Lines, l => Assert.InRange(l.NetAmount, 0m, l.LineTotal));
        }
    }

    [Theory]
    [InlineData(DiscountType.Percent, 100, false)]
    [InlineData(DiscountType.Percent, 100.01, true)]
    [InlineData(DiscountType.Amount, 50, false)]
    [InlineData(DiscountType.Amount, 50.01, true)]
    [InlineData(null, 999, false)]
    public void A_discount_cant_be_more_than_its_amount(DiscountType? type, double value, bool tooBig)
        => Assert.Equal(tooBig, PurchaseTotals.IsDiscountTooBig(50, type, (decimal)value));

    [Fact]
    public void The_largest_accepted_invoice_still_computes()
    {
        var totals = PurchaseTotals.Calculate([new(99_999, 9_999_999.99m), new(1, 0.01m)], DiscountType.Amount, 0.01m, 100);

        Assert.True(totals.LinesTotal <= PurchaseTotals.MaxLinesTotal);
        Assert.Equal(totals.NetAmount, totals.Lines.Sum(l => l.NetAmount));
    }

    [Fact]
    public void Unit_cost_keeps_four_decimals()
        => Assert.Equal(33.3333m, PurchaseTotals.UnitCost(100, 3));
}
