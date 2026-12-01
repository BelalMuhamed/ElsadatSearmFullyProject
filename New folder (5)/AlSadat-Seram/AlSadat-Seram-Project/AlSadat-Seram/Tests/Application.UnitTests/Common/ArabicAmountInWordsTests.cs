using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Unit tests for <see cref="ArabicAmountInWords"/> and <see cref="ArabicDigits"/> (F12) — pure, no DB.</summary>
public class ArabicAmountInWordsTests
{
    [Theory]
    [InlineData("121859", "مائة وواحد وعشرون ألفًا وثمانمائة وتسعة وخمسون جنيهًا لا غير")] // screen 19
    [InlineData("0", "صفر جنيه لا غير")]
    [InlineData("1", "جنيه واحد لا غير")]
    [InlineData("2", "جنيهان لا غير")]
    [InlineData("3", "ثلاثة جنيهات لا غير")]
    [InlineData("10", "عشرة جنيهات لا غير")]
    [InlineData("11", "أحد عشر جنيهًا لا غير")]
    [InlineData("12", "اثنا عشر جنيهًا لا غير")]
    [InlineData("20", "عشرون جنيهًا لا غير")]
    [InlineData("99", "تسعة وتسعون جنيهًا لا غير")]
    [InlineData("100", "مائة جنيه لا غير")]
    [InlineData("200", "مائتا جنيه لا غير")]
    [InlineData("250", "مائتان وخمسون جنيهًا لا غير")]
    [InlineData("1000", "ألف جنيه لا غير")]
    [InlineData("2000", "ألفا جنيه لا غير")]
    [InlineData("2100", "ألفان ومائة جنيه لا غير")]
    [InlineData("3000", "ثلاثة آلاف جنيه لا غير")]
    [InlineData("11000", "أحد عشر ألفًا جنيه لا غير")]
    [InlineData("200000", "مائتا ألف جنيه لا غير")]
    [InlineData("1000000", "مليون جنيه لا غير")]
    [InlineData("5000000", "خمسة ملايين جنيه لا غير")]
    [InlineData("1001001", "مليون وألف وواحد جنيه لا غير")]
    public void Whole_pounds(string amount, string expected)
        => Assert.Equal(expected, ArabicAmountInWords.ToWords(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("0.50", "خمسون قرشًا لا غير")]
    [InlineData("0.01", "قرش واحد لا غير")]
    [InlineData("10.25", "عشرة جنيهات وخمسة وعشرون قرشًا لا غير")]
    [InlineData("1.05", "جنيه واحد وخمسة قروش لا غير")]
    [InlineData("1.999", "جنيهان لا غير")] // rounded to piasters first
    public void Pounds_and_piasters(string amount, string expected)
        => Assert.Equal(expected, ArabicAmountInWords.ToWords(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Negative_amount_is_refused()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ArabicAmountInWords.ToWords(-1m));

    [Fact]
    public void Amount_over_the_maximum_is_refused()
        => Assert.Throws<ArgumentOutOfRangeException>(() => ArabicAmountInWords.ToWords(ArabicAmountInWords.MaxAmount + 1m));

    [Fact]
    public void Largest_amount_has_words()
        => Assert.StartsWith("تسعمائة وتسعة وتسعون مليارًا", ArabicAmountInWords.ToWords(ArabicAmountInWords.MaxAmount));

    [Theory]
    [InlineData("INV-1040", "INV-١٠٤٠")]
    [InlineData("18 / 10 / 2026", "١٨ / ١٠ / ٢٠٢٦")]
    [InlineData("", "")]
    public void Digits_become_arabic_indic(string text, string expected)
        => Assert.Equal(expected, ArabicDigits.Convert(text));

    [Theory]
    [InlineData("121859", "١٢١٬٨٥٩")]
    [InlineData("1450.5", "١٬٤٥٠٫٥٠")]
    [InlineData("0", "٠")]
    public void Numbers_are_grouped_in_arabic_indic(string value, string expected)
        => Assert.Equal(expected, ArabicDigits.FormatNumber(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
}
