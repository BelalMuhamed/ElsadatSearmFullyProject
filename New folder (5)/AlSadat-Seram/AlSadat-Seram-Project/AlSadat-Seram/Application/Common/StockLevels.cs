namespace Application.Common;

/// <summary>How a product's quantity in a warehouse stands against its minimum (contract M4 §2.4).</summary>
public enum StockLevel : byte
{
    /// <summary>نفد: nothing left.</summary>
    Out = 1,

    /// <summary>حرج · تحت الحد: above zero, below the minimum.</summary>
    Critical = 2,

    /// <summary>قرّب من الحد: from the minimum up to <see cref="StockLevels.NearFactor"/> of it.</summary>
    Near = 3,

    /// <summary>سليم.</summary>
    Safe = 4,

    /// <summary>«—»: the warehouse has no stock line for the product.</summary>
    NotStocked = 5
}

/// <summary>Computes <see cref="StockLevel"/> on the server, the same for the matrix, the product file and alerts.</summary>
public static class StockLevels
{
    /// <summary>«Near the minimum» goes up to 125% of it (D128).</summary>
    public const decimal NearFactor = 1.25m;

    /// <summary>The level of <paramref name="quantity"/> (null = no stock line) against <paramref name="minimum"/> (0 = none).</summary>
    public static StockLevel Of(decimal? quantity, decimal minimum)
    {
        if (quantity is not { } value)
            return StockLevel.NotStocked;
        if (value <= 0)
            return StockLevel.Out;
        if (minimum <= 0)
            return StockLevel.Safe;
        if (value < minimum)
            return StockLevel.Critical;
        return value <= minimum * NearFactor ? StockLevel.Near : StockLevel.Safe;
    }

    /// <summary>
    /// True when a balance drops from above the minimum (near or safe) to below it or to zero:
    /// the moment the low-stock alert goes out, once per drop (M4 §1.7, F8).
    /// </summary>
    /// <param name="before">The balance before the movement.</param>
    /// <param name="after">The balance after it.</param>
    /// <param name="minimum">The product's minimum per warehouse (0 = none: only running out alerts).</param>
    public static bool DroppedBelowMinimum(decimal before, decimal after, decimal minimum)
        => Of(before, minimum) is StockLevel.Near or StockLevel.Safe
           && Of(after, minimum) is StockLevel.Critical or StockLevel.Out;
}
