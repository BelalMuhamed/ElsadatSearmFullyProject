using System.Globalization;

namespace Application.Common;

/// <summary>
/// Writes an Egyptian-pound amount in Arabic words for printed documents (F12, screen 19), e.g.
/// <c>121859</c> → «مائة وواحد وعشرون ألفًا وثمانمائة وتسعة وخمسون جنيهًا لا غير».
/// The counted noun follows the last two digits of its number (جنيه، جنيهان، جنيهات، جنيهًا).
/// </summary>
public static class ArabicAmountInWords
{
    private const string Suffix = "لا غير";
    private const string Zero = "صفر";
    private const int PiastersPerPound = 100;

    /// <summary>The largest amount supported: just under one trillion pounds.</summary>
    public const decimal MaxAmount = 999_999_999_999.99m;

    private static readonly string[] Ones =
    [
        "", "واحد", "اثنان", "ثلاثة", "أربعة", "خمسة", "ستة", "سبعة", "ثمانية", "تسعة",
        "عشرة", "أحد عشر", "اثنا عشر", "ثلاثة عشر", "أربعة عشر", "خمسة عشر", "ستة عشر",
        "سبعة عشر", "ثمانية عشر", "تسعة عشر"
    ];

    private static readonly string[] Tens =
        ["", "", "عشرون", "ثلاثون", "أربعون", "خمسون", "ستون", "سبعون", "ثمانون", "تسعون"];

    private static readonly string[] Hundreds =
        ["", "مائة", "مائتان", "ثلاثمائة", "أربعمائة", "خمسمائة", "ستمائة", "سبعمائة", "ثمانمائة", "تسعمائة"];

    /// <summary>
    /// The forms of a counted noun: one, two, 3–10, 11–99 (singular after hundreds), and the dual
    /// without «ن» used when the currency noun follows it directly (ألفا جنيه).
    /// </summary>
    private sealed record Noun(string Singular, string Dual, string Plural, string Accusative, string DualConstruct);

    private static readonly Noun Pound = new("جنيه", "جنيهان", "جنيهات", "جنيهًا", "جنيها");
    private static readonly Noun Piaster = new("قرش", "قرشان", "قروش", "قرشًا", "قرشا");

    private static readonly Noun[] Scales =
    [
        new("ألف", "ألفان", "آلاف", "ألفًا", "ألفا"),
        new("مليون", "مليونان", "ملايين", "مليونًا", "مليونا"),
        new("مليار", "ملياران", "مليارات", "مليارًا", "مليارا")
    ];

    /// <summary>
    /// Converts <paramref name="amount"/> (rounded to piasters) to words ending in «لا غير».
    /// </summary>
    /// <param name="amount">Zero or more, at most <see cref="MaxAmount"/>.</param>
    /// <returns>The amount in Arabic words.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When the amount is negative or too large.</exception>
    public static string ToWords(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, MaxAmount);

        var rounded = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        var pounds = (long)decimal.Truncate(rounded);
        var piasters = (int)((rounded - pounds) * PiastersPerPound);

        if (pounds == 0 && piasters == 0)
            return $"{Zero} {Pound.Singular} {Suffix}";

        var parts = new List<string>();
        if (pounds > 0)
            parts.Add(Counted(pounds, Pound));
        if (piasters > 0)
            parts.Add(Counted(piasters, Piaster));

        return $"{string.Join(" و", parts)} {Suffix}";
    }

    /// <summary>A number followed by its noun: «جنيه واحد»، «جنيهان»، «ثلاثة جنيهات»، «مائة جنيه».</summary>
    private static string Counted(long number, Noun noun) => number switch
    {
        1 => $"{noun.Singular} {Ones[1]}",
        2 => noun.Dual,
        _ => $"{NumberWords(number)} {NounAfter(number, noun)}"
    };

    /// <summary>The noun form that follows a number of 3 or more.</summary>
    private static string NounAfter(long number, Noun noun)
    {
        var lastTwo = number % 100;
        return lastTwo switch
        {
            >= 3 and <= 10 => noun.Plural,
            >= 11 and <= 99 => noun.Accusative,
            _ => noun.Singular
        };
    }

    /// <summary>The words of a whole number, groups joined with «و», biggest first.</summary>
    private static string NumberWords(long number)
    {
        var groups = new List<string>();
        for (var scale = Scales.Length; scale >= 0; scale--)
        {
            var divisor = (long)Math.Pow(1000, scale);
            var group = (int)(number / divisor % 1000);
            if (group == 0)
                continue;

            var lastGroup = number % divisor == 0;
            groups.Add(scale == 0 ? GroupWords(group) : ScaledGroup(group, Scales[scale - 1], lastGroup));
        }

        return string.Join(" و", groups);
    }

    /// <summary>
    /// A thousands/millions/billions group: «ألف»، «ألفان ومائة»، «ألفا جنيه»، «ثلاثة آلاف»، «مائتا ألف».
    /// <paramref name="lastGroup"/> is true when nothing but the currency noun follows it.
    /// </summary>
    private static string ScaledGroup(int group, Noun scale, bool lastGroup) => group switch
    {
        1 => scale.Singular,
        2 => lastGroup ? scale.DualConstruct : scale.Dual,
        _ => $"{GroupWords(group)} {NounAfter(group, scale)}"
    };

    /// <summary>
    /// Words for 1–999. A noun always follows the group, so a round «مائتان» loses its «ن» (مائتا ألف، مائتا جنيه).
    /// </summary>
    private static string GroupWords(int group)
    {
        var hundreds = group / 100;
        var rest = group % 100;
        var words = new List<string>();

        if (hundreds > 0)
            words.Add(hundreds == 2 && rest == 0 ? "مائتا" : Hundreds[hundreds]);

        if (rest is > 0 and < 20)
            words.Add(Ones[rest]);
        else if (rest >= 20)
            words.Add(rest % 10 == 0 ? Tens[rest / 10] : $"{Ones[rest % 10]} و{Tens[rest / 10]}");

        return string.Join(" و", words);
    }
}

/// <summary>Arabic-Indic digits (٠١٢٣) for printed Arabic documents, as screen 19 shows them.</summary>
public static class ArabicDigits
{
    private const char ArabicZero = '٠';
    private const char ArabicThousandsSeparator = '٬';
    private const char ArabicDecimalSeparator = '٫';

    /// <summary>Replaces the Western digits 0–9 in <paramref name="text"/> with Arabic-Indic ones; other characters stay.</summary>
    /// <param name="text">Any text; null gives an empty string.</param>
    /// <returns>The same text with Arabic-Indic digits.</returns>
    public static string Convert(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        return string.Create(text.Length, text, static (span, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                var c = source[i];
                span[i] = c is >= '0' and <= '9' ? (char)(ArabicZero + (c - '0')) : c;
            }
        });
    }

    /// <summary>A number with grouping (١٢١٬٨٥٩ or ١٢١٬٨٥٩٫٥٠): no decimals when it is whole.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The formatted number in Arabic-Indic digits.</returns>
    public static string FormatNumber(decimal value)
        => Arabic(value.ToString(decimal.Truncate(value) == value ? "#,0" : "#,0.00", CultureInfo.InvariantCulture));

    /// <summary>A quantity in Arabic digits with up to three decimals, the fraction only when there is one (D124): ١٢ / ١٢٫٥.</summary>
    /// <param name="value">The quantity.</param>
    public static string FormatQuantity(decimal value)
        => Arabic(value.ToString(QuantityFormat, CultureInfo.InvariantCulture));

    /// <summary>Western grouping and decimal marks to Arabic ones, digits included.</summary>
    private static string Arabic(string western)
        => Convert(western.Replace(',', ArabicThousandsSeparator).Replace('.', ArabicDecimalSeparator));

    /// <summary>Grouped, up to three decimals, none when whole.</summary>
    public const string QuantityFormat = "#,0.###";
}
