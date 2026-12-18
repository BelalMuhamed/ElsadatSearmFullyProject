namespace Application.Common;

/// <summary>Product codes (contract M4 §1.3): upper-case English letters, digits and «-», stored upper-case.</summary>
public static class ProductCodes
{
    /// <summary>The code as stored: trimmed and upper-case.</summary>
    public static string Normalize(string code) => code.Trim().ToUpperInvariant();

    /// <summary>True when the stored form is not empty and has only A–Z, 0–9 and «-».</summary>
    public static bool IsValid(string code)
    {
        var normalized = Normalize(code);
        return normalized.Length > 0 && normalized.All(c => c is (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-');
    }
}
