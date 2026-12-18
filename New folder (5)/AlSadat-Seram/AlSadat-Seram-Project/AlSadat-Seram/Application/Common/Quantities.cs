namespace Application.Common;

/// <summary>Quantities are <c>decimal(18,3)</c> everywhere (D124).</summary>
public static class Quantities
{
    /// <summary>Decimals a quantity keeps.</summary>
    public const int Decimals = 3;

    /// <summary>The largest quantity a document line accepts.</summary>
    public const decimal Max = 999_999_999m;

    /// <summary>True when <paramref name="quantity"/> has at most three decimals, so saving never rounds it.</summary>
    public static bool HasValidScale(decimal quantity) => decimal.Round(quantity, Decimals) == quantity;

    /// <summary>True for a document line's quantity: above zero, within <see cref="Max"/>, three decimals at most.</summary>
    public static bool IsValidLine(decimal? quantity) => quantity is > 0 and <= Max && HasValidScale(quantity.Value);

    /// <summary>The quantity inside a message: up to three decimals, Latin digits.</summary>
    public static string Format(decimal quantity) => quantity.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>True for a counted quantity: zero or more, within <see cref="Max"/>, three decimals at most.</summary>
    public static bool IsValidCount(decimal quantity) => quantity is >= 0 and <= Max && HasValidScale(quantity);
}
