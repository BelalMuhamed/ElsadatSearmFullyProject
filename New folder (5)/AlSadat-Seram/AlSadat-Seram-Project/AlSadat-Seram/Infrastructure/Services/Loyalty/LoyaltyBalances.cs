using Application.DTOs.Loyalty;

namespace Infrastructure.Services.Loyalty;

/// <summary>The points arithmetic, apart from the database so it can be tested alone.</summary>
public static class LoyaltyBalances
{
    /// <summary>
    /// Runs the lines in order on running balances. A line that would take a wallet below zero stops
    /// everything: the caller writes nothing.
    /// </summary>
    /// <param name="lines">The batch's lines.</param>
    /// <param name="opening">The current balance of every wallet in <paramref name="lines"/>.</param>
    /// <returns>The balance after each line, or the wallet that fell short and what it had at that line.</returns>
    public static LoyaltyRun Run(IReadOnlyList<LoyaltyLine> lines, IReadOnlyDictionary<int, int> opening)
    {
        var balances = new Dictionary<int, int>(opening);
        var results = new List<LoyaltyEntryResult>(lines.Count);
        foreach (var line in lines)
        {
            var available = balances[line.WalletId];
            var after = checked(available + line.Points);
            // Only spending can be refused; the database keeps the balance at zero or more.
            if (after < 0)
                return new LoyaltyRun([], new LoyaltyShortage(line.WalletId, available));
            balances[line.WalletId] = after;
            results.Add(new LoyaltyEntryResult(line.WalletId, after));
        }
        return new LoyaltyRun(results, null);
    }
}

/// <summary>What <see cref="LoyaltyBalances.Run"/> found; <paramref name="Results"/> is empty when refused.</summary>
public sealed record LoyaltyRun(IReadOnlyList<LoyaltyEntryResult> Results, LoyaltyShortage? Shortage);

/// <summary>The wallet that doesn't have enough, and what it has.</summary>
public sealed record LoyaltyShortage(int WalletId, int Available);
