using System.Globalization;
using System.Text;

namespace Application.Common;

/// <summary>Comparing names typed by people: exactly, and «did you mean» for a near miss.</summary>
public static class NameMatching
{
    /// <summary>One letter may differ for every this many letters, and at least one always may.</summary>
    private const int LettersPerMistake = 4;

    /// <summary>The form compared exactly: trimmed, single spaces, upper case.</summary>
    public static string Key(string name)
        => string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    /// <summary>The text without Arabic or Latin accents («موزّع» → «موزع»).</summary>
    public static string WithoutMarks(string text)
        => string.Concat(text.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));

    /// <summary>The name nearest to <paramref name="name"/>, or null when none is near enough to suggest.</summary>
    public static string? Closest(string name, IEnumerable<string> names)
    {
        var target = Fold(name);
        var allowed = Math.Max(1, target.Length / LettersPerMistake);
        return names
            .Select(candidate => (Name: candidate, Distance: Distance(target, Fold(candidate))))
            .Where(x => x.Distance <= allowed)
            .OrderBy(x => x.Distance)
            .Select(x => x.Name)
            .FirstOrDefault();
    }

    /// <summary>
    /// <see cref="Key"/> without accents, and with the letters people swap when writing Arabic as one:
    /// أ إ آ ا, ة ه, ى ي («زفتي» is «زفتى»).
    /// </summary>
    public static string Fold(string name)
    {
        var text = new StringBuilder();
        foreach (var c in WithoutMarks(Key(name)))
        {
            text.Append(c switch
            {
                'أ' or 'إ' or 'آ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                _ => c
            });
        }
        return text.ToString();
    }

    /// <summary>The fewest letters to add, remove or change to turn one text into the other.</summary>
    private static int Distance(string a, string b)
    {
        var previous = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var current = new int[b.Length + 1];
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var change = previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                current[j] = Math.Min(change, Math.Min(previous[j], current[j - 1]) + 1);
            }
            previous = current;
        }
        return previous[b.Length];
    }
}
