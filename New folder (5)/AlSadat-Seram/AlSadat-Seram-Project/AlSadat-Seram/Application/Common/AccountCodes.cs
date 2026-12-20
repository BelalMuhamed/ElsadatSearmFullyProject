using System.Globalization;

namespace Application.Common;

/// <summary>
/// Pure helpers for the dotted account codes (D9, contract M3 §1.2): the numeric sort key and the
/// next child code. No DB; the migration <c>M3Accounts</c> computes the same key in SQL.
/// </summary>
public static class AccountCodes
{
    /// <summary>Digits each segment is padded to in <see cref="SortKey"/>.</summary>
    public const int SegmentWidth = 4;

    /// <summary>Largest number a segment may have, so the sort key stays numeric.</summary>
    public const int MaxSegment = 9999;

    private const char Separator = '.';

    /// <summary>
    /// The code with every segment padded to <see cref="SegmentWidth"/> digits:
    /// <c>1.1.10</c> → <c>0001.0001.0010</c>, so <c>1.2</c> sorts before <c>1.10</c> as text.
    /// </summary>
    /// <param name="code">A dotted code of positive whole numbers.</param>
    /// <exception cref="ArgumentException">A segment isn't a number from 1 to <see cref="MaxSegment"/>.</exception>
    public static string SortKey(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return string.Join(Separator, code.Split(Separator).Select(segment => Segment(segment, code).ToString(
            new string('0', SegmentWidth), CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// The code of a new sub-account: <c>{parent}.{largest last segment among the siblings + 1}</c>,
    /// or <c>{parent}.1</c> for the first one.
    /// </summary>
    /// <param name="parentCode">The parent's code.</param>
    /// <param name="siblingCodes">The codes of the parent's current sub-accounts.</param>
    /// <exception cref="InvalidOperationException">The parent already has <see cref="MaxSegment"/> sub-accounts.</exception>
    public static string NextChildCode(string parentCode, IEnumerable<string> siblingCodes)
        => NextChildCodes(parentCode, siblingCodes, count: 1)[0];

    /// <summary><see cref="NextChildCode"/> for several new sub-accounts at once, in order.</summary>
    /// <param name="parentCode">The parent's code.</param>
    /// <param name="siblingCodes">The codes of the parent's current sub-accounts.</param>
    /// <param name="count">How many codes.</param>
    /// <exception cref="InvalidOperationException">The parent would pass <see cref="MaxSegment"/> sub-accounts.</exception>
    public static IReadOnlyList<string> NextChildCodes(string parentCode, IEnumerable<string> siblingCodes, int count)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(parentCode);
        var last = siblingCodes
            .Select(code => code[(code.LastIndexOf(Separator) + 1)..])
            .Select(segment => int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        if (last + count > MaxSegment)
            throw new InvalidOperationException($"Account {parentCode} can't pass {MaxSegment} sub-accounts.");
        return [.. Enumerable.Range(last + 1, count).Select(n => $"{parentCode}{Separator}{n.ToString(CultureInfo.InvariantCulture)}")];
    }

    private static int Segment(string segment, string code)
        => int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is >= 1 and <= MaxSegment
            ? n
            : throw new ArgumentException($"'{code}' isn't a dotted code of numbers from 1 to {MaxSegment}.", nameof(code));
}
