namespace Application.Common;

/// <summary>An invoice line as the confirmation needs it.</summary>
public sealed record ReceivableLine(int LineId, int ProductId, decimal Quantity, decimal NetAmount);

/// <summary>How much of a line a warehouse receives.</summary>
public sealed record ReceiptShare(int LineId, int WarehouseId, decimal Quantity);

/// <summary>One receipt with its cost.</summary>
/// <param name="UnitCost">What each unit enters the stock at.</param>
/// <param name="Amount">Its part of the line's net amount, for the entry.</param>
public sealed record CostedReceipt(int LineId, int ProductId, int WarehouseId, decimal Quantity, decimal UnitCost, decimal Amount);

/// <summary>Why a split of the invoice over the warehouses can't be read.</summary>
public enum ReceivingProblem
{
    /// <summary>A quantity that isn't above zero with three decimals at most.</summary>
    InvalidQuantity = 1,

    /// <summary>A line that isn't in the invoice: the draft was saved again since the page opened.</summary>
    UnknownLine = 2,

    /// <summary>More of a line than the invoice has.</summary>
    OverAllocated = 3
}

/// <summary>
/// Splits a purchase invoice over the warehouses that receive it (contract M6 §1.5, D169). Pure: the preview and
/// the confirmation both use it, so they can't differ.
/// </summary>
public static class PurchaseReceiving
{
    /// <summary>The first problem and its line, or null. A line that isn't fully allocated is not a problem here.</summary>
    public static (ReceivingProblem Problem, int LineId)? ProblemOf(IReadOnlyList<ReceivableLine> lines, IReadOnlyList<ReceiptShare> receipts)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(receipts);
        var byId = lines.ToDictionary(l => l.LineId);
        foreach (var receipt in receipts)
        {
            if (!byId.ContainsKey(receipt.LineId))
                return (ReceivingProblem.UnknownLine, receipt.LineId);
            if (!Quantities.IsValidLine(receipt.Quantity))
                return (ReceivingProblem.InvalidQuantity, receipt.LineId);
        }

        var over = lines.FirstOrDefault(l => Allocated(l.LineId, receipts) > l.Quantity);
        return over is null ? null : (ReceivingProblem.OverAllocated, over.LineId);
    }

    /// <summary>How much of a line has a warehouse.</summary>
    public static decimal Allocated(int lineId, IEnumerable<ReceiptShare> receipts)
        => receipts.Where(r => r.LineId == lineId).Sum(r => r.Quantity);

    /// <summary>
    /// Costs every receipt, in the order the stock moves: by line, then by warehouse. The amounts of a fully
    /// allocated line add up to its net amount exactly; what is still to allocate keeps its part.
    /// </summary>
    public static IReadOnlyList<CostedReceipt> Cost(IReadOnlyList<ReceivableLine> lines, IReadOnlyList<ReceiptShare> receipts)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(receipts);
        var costed = new List<CostedReceipt>();
        foreach (var line in lines.OrderBy(l => l.LineId))
        {
            var shares = receipts
                .Where(r => r.LineId == line.LineId)
                .GroupBy(r => r.WarehouseId)
                .Select(g => (WarehouseId: g.Key, Quantity: g.Sum(r => r.Quantity)))
                .OrderBy(s => s.WarehouseId)
                .ToList();
            var weights = shares.ConvertAll(s => s.Quantity);
            weights.Add(line.Quantity - weights.Sum());
            var amounts = PurchaseTotals.Share(line.NetAmount, weights);
            var unitCost = PurchaseTotals.UnitCost(line.NetAmount, line.Quantity);
            costed.AddRange(shares.Select((s, i) =>
                new CostedReceipt(line.LineId, line.ProductId, s.WarehouseId, s.Quantity, unitCost, amounts[i])));
        }
        return costed;
    }
}
