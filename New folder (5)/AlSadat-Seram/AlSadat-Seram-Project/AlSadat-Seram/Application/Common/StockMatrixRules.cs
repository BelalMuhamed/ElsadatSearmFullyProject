namespace Application.Common;

/// <summary>What the total of a matrix row suggests doing (contract M4 §2.4).</summary>
public enum StockHint : byte
{
    /// <summary>The total is enough but some warehouse is out or below the minimum: transfer.</summary>
    Misdistributed = 1,

    /// <summary>The total itself is out or below the minimum: buy.</summary>
    NeedsPurchase = 2
}

/// <summary>The last cell of a matrix row.</summary>
/// <param name="Quantity">The sum over the warehouses; null when no warehouse stocks the product.</param>
/// <param name="MinTotal">The minimum × the warehouses that stock it.</param>
/// <param name="Level">The total against <paramref name="MinTotal"/>.</param>
/// <param name="Hint">Null = nothing to do.</param>
public readonly record struct StockMatrixTotal(decimal? Quantity, decimal MinTotal, StockLevel Level, StockHint? Hint);

/// <summary>Computes the matrix's totals from its cells, so the screen and the export agree.</summary>
public static class StockMatrixRules
{
    /// <summary>True for a cell that needs attention: out or below the minimum.</summary>
    public static bool NeedsAttention(StockLevel level) => level is StockLevel.Out or StockLevel.Critical;

    /// <summary>The total of a product's cells (null = the warehouse doesn't stock it).</summary>
    /// <param name="quantities">One value per shown warehouse.</param>
    /// <param name="minimum">The product's minimum per warehouse.</param>
    public static StockMatrixTotal Total(IReadOnlyCollection<decimal?> quantities, decimal minimum)
    {
        var stocked = quantities.Count(q => q is not null);
        if (stocked == 0)
            return new StockMatrixTotal(null, 0, StockLevel.NotStocked, null);

        var total = quantities.Sum(q => q ?? 0);
        var minTotal = minimum * stocked;
        var level = StockLevels.Of(total, minTotal);
        StockHint? hint = NeedsAttention(level)
            ? StockHint.NeedsPurchase
            : quantities.Any(q => NeedsAttention(StockLevels.Of(q, minimum))) ? StockHint.Misdistributed : null;
        return new StockMatrixTotal(total, minTotal, level, hint);
    }
}
