namespace Domain.Common;

/// <summary>A row's version as a screen carries it, from the read to the save (D33).</summary>
public static class RowVersions
{
    private const int Length = 8;

    /// <summary>The text a screen gets.</summary>
    /// <param name="rowVersion">The row's version.</param>
    public static string ToText(byte[] rowVersion) => Convert.ToBase64String(rowVersion);

    /// <summary>Reads the text a screen sent back; false when it isn't a version.</summary>
    /// <param name="text">What the screen sent.</param>
    /// <param name="rowVersion">The version, to compare with the stored row's.</param>
    public static bool TryRead(string text, out byte[] rowVersion)
    {
        rowVersion = new byte[Length];
        return Convert.TryFromBase64String(text, rowVersion, out var written) && written == Length;
    }
}
