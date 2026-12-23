namespace Application.Common;

/// <summary>An invoice line and what went back of it in confirmed returns.</summary>
public sealed record ReturnableLine(int LineId, int ProductId, decimal Quantity, decimal NetAmount, decimal ReturnedQuantity, decimal ReturnedNet)
{
    /// <summary>How much of it can still go back.</summary>
    public decimal Left => Quantity - ReturnedQuantity;
}

/// <summary>The invoice's own amounts, and those of its confirmed returns.</summary>
public sealed record ReturnableAmounts(decimal NetAmount, decimal VatAmount, decimal ReturnedNet, decimal ReturnedVat);

/// <summary>How much of a line leaves a warehouse.</summary>
public sealed record ReturnShare(int LineId, int WarehouseId, decimal Quantity);

/// <summary>One share with its value before VAT.</summary>
public sealed record ReturnedShare(int LineId, int ProductId, int WarehouseId, decimal Quantity, decimal NetAmount);

/// <summary>What the goods leaving one warehouse cost the stock.</summary>
public sealed record WarehouseCost(int WarehouseId, decimal Amount);

/// <summary>Why the quantities of a return can't be taken.</summary>
public enum ReturnProblem
{
    /// <summary>A quantity that isn't above zero with three decimals at most.</summary>
    InvalidQuantity = 1,

    /// <summary>A line of another invoice.</summary>
    UnknownLine = 2,

    /// <summary>More than was bought and didn't go back yet.</summary>
    TooMuch = 3
}

/// <summary>
/// The amounts of a purchase return (contract M6 §1.7, §1.8). Pure: the draft, the preview and the confirmation
/// all use it, so they can't differ. The returns of an invoice never add up to more than the invoice.
/// </summary>
public sealed record PurchaseReturning(IReadOnlyList<ReturnedShare> Shares, decimal NetAmount, decimal VatAmount)
{
    /// <summary>What is taken off the supplier's balance.</summary>
    public decimal TotalAmount => NetAmount + VatAmount;

    /// <summary>The first problem and its line, or null.</summary>
    public static (ReturnProblem Problem, int LineId)? ProblemOf(IReadOnlyList<ReturnableLine> lines, IReadOnlyList<ReturnShare> shares)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(shares);
        var byId = lines.ToDictionary(l => l.LineId);
        foreach (var share in shares)
        {
            if (!byId.ContainsKey(share.LineId))
                return (ReturnProblem.UnknownLine, share.LineId);
            if (!Quantities.IsValidLine(share.Quantity))
                return (ReturnProblem.InvalidQuantity, share.LineId);
        }

        var over = lines.FirstOrDefault(l => shares.Where(s => s.LineId == l.LineId).Sum(s => s.Quantity) > l.Left);
        return over is null ? null : (ReturnProblem.TooMuch, over.LineId);
    }

    /// <summary>Computes every amount. The input must have passed <see cref="ProblemOf"/>.</summary>
    public static PurchaseReturning Calculate(
        IReadOnlyList<ReturnableLine> lines, ReturnableAmounts invoice, IReadOnlyList<ReturnShare> shares)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(shares);
        var returned = new List<ReturnedShare>();
        foreach (var line in lines.OrderBy(l => l.LineId))
        {
            var parts = shares
                .Where(s => s.LineId == line.LineId)
                .GroupBy(s => s.WarehouseId)
                .Select(g => (WarehouseId: g.Key, Quantity: g.Sum(s => s.Quantity)))
                .OrderBy(p => p.WarehouseId)
                .ToList();
            if (parts.Count == 0)
                continue;

            var quantities = parts.ConvertAll(p => p.Quantity);
            var amounts = PurchaseTotals.Share(
                Part(line.NetAmount, line.ReturnedNet, quantities.Sum(), line.Quantity, line.Left), quantities);
            returned.AddRange(parts.Select((p, i) => new ReturnedShare(line.LineId, line.ProductId, p.WarehouseId, p.Quantity, amounts[i])));
        }

        var net = returned.Sum(r => r.NetAmount);
        var vat = net == 0m ? 0m : Part(invoice.VatAmount, invoice.ReturnedVat, net, invoice.NetAmount, invoice.NetAmount - invoice.ReturnedNet);
        return new PurchaseReturning(returned, net, vat);
    }

    /// <summary>What the goods cost the stock, per warehouse, in piasters: these are the entry's inventory lines.</summary>
    /// <param name="unitCosts">The average cost by (warehouse, product).</param>
    public IReadOnlyList<WarehouseCost> Costs(IReadOnlyDictionary<(int WarehouseId, int ProductId), decimal> unitCosts)
        => Shares
            .GroupBy(s => s.WarehouseId)
            .OrderBy(g => g.Key)
            .Select(g => new WarehouseCost(g.Key, Round(g.Sum(s => s.Quantity * unitCosts[(g.Key, s.ProductId)]))))
            .ToList();

    /// <summary><paramref name="part"/> ÷ <paramref name="whole"/> of an amount; the last part takes exactly what is left of it.</summary>
    private static decimal Part(decimal amount, decimal taken, decimal part, decimal whole, decimal left)
        => part == left ? amount - taken : Math.Min(Round(amount * part / whole), amount - taken);

    private static decimal Round(decimal amount) => decimal.Round(amount, PurchaseTotals.MoneyDecimals, MidpointRounding.AwayFromZero);
}
