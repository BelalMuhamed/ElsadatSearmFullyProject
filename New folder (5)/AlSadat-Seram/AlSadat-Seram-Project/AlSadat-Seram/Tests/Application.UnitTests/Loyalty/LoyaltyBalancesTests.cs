using Application.DTOs.Loyalty;
using Domain.Enums;
using Infrastructure.Services.Loyalty;
using Xunit;

namespace Application.UnitTests.Loyalty;

/// <summary>Contract M5 §1.7: running balances, and nothing is written when any line falls short.</summary>
public class LoyaltyBalancesTests
{
    private static LoyaltyLine Line(int wallet, int points) => new(wallet, LoyaltyReason.InvoiceConfirmed, points);

    [Fact]
    public void Each_line_gets_the_balance_after_it()
    {
        var run = LoyaltyBalances.Run([Line(1, 221), Line(2, 5), Line(1, -100)], new Dictionary<int, int> { [1] = 79, [2] = 0 });

        Assert.Null(run.Shortage);
        Assert.Equal([300, 5, 200], run.Results.Select(r => r.BalanceAfter));
    }

    [Fact]
    public void The_last_balance_is_the_opening_one_plus_the_entries()
    {
        int[] points = [50, -20, 7, -37];
        var run = LoyaltyBalances.Run([.. points.Select(p => Line(1, p))], new Dictionary<int, int> { [1] = 10 });

        Assert.Equal(10 + points.Sum(), run.Results[^1].BalanceAfter);
    }

    [Fact]
    public void Spending_everything_is_allowed()
        => Assert.Equal(0, LoyaltyBalances.Run([Line(1, -40)], new Dictionary<int, int> { [1] = 40 }).Results[0].BalanceAfter);

    [Fact]
    public void One_short_line_refuses_the_whole_batch_with_what_was_left()
    {
        // The second line is short only because of the first one.
        var run = LoyaltyBalances.Run([Line(1, -30), Line(1, -30), Line(2, 5)], new Dictionary<int, int> { [1] = 50, [2] = 0 });

        Assert.Empty(run.Results);
        Assert.Equal(new LoyaltyShortage(1, 20), run.Shortage);
    }
}
