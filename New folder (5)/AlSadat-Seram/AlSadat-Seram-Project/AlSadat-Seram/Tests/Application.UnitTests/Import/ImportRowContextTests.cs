using Application.Common.Import;
using Xunit;

namespace Application.UnitTests.Import;

/// <summary>Unit tests for <see cref="ImportRowContext"/> and <see cref="ImportRows"/> (FE-S4) — pure.</summary>
public class ImportRowContextTests
{
    private static ImportRowContext Row(string? value, int row = 2) => new(row, new Dictionary<string, string?> { ["x"] = value });

    [Theory]
    [InlineData("١٥", 15)]
    [InlineData("۱۵", 15)] // Persian digits
    [InlineData("15", 15)]
    [InlineData("١٬٢٠٠", 1200)]
    [InlineData("1,200", 1200)]
    [InlineData("-٣", -3)]
    public void Integer_reads_arabic_and_latin_digits(string text, int expected)
    {
        var row = Row(text);
        Assert.Equal(expected, row.Integer("x", -10, 5000));
        Assert.True(row.IsValid);
    }

    [Fact]
    public void Decimal_reads_the_arabic_decimal_separator()
        => Assert.Equal(2.5m, Row("٢٫٥").Decimal("x", 0, 100));

    [Fact]
    public void Empty_cell_is_null_without_an_error()
    {
        var row = Row(null);
        Assert.Null(row.Integer("x", 0, 100));
        Assert.True(row.IsValid);
    }

    [Theory]
    [InlineData("خمسة", ImportErrorCodes.NotANumber)]
    [InlineData("2.5", ImportErrorCodes.NotAWholeNumber)]
    [InlineData("١٥٠", ImportErrorCodes.OutOfRange)]
    public void Wrong_number_adds_its_error(string text, string key)
    {
        var row = Row(text);
        Assert.Null(row.Integer("x", 0, 100));
        Assert.Equal(key, Assert.Single(row.Errors).MessageKey);
        Assert.True(row.HasError("x"));
    }

    [Fact]
    public void Out_of_range_carries_the_bounds()
        => Assert.Equal([0m, 100m], Assert.Single(Tap(Row("150"), r => r.Integer("x", 0, 100)).Errors).Args);

    [Fact]
    public void Text_longer_than_allowed_is_an_error()
    {
        var row = Row("محلات النجار");
        Assert.Null(row.Text("x", 5));
        Assert.Equal(ImportErrorCodes.TooLong, Assert.Single(row.Errors).MessageKey);
    }

    [Fact]
    public void Duplicates_point_to_the_first_row()
    {
        var rows = new[] { Row("0100", 2), Row("0101", 3), Row("0100", 7), Row(null, 8) };
        ImportRows.MarkDuplicates(rows, "x");

        Assert.True(rows[0].IsValid);
        Assert.True(rows[1].IsValid);
        Assert.True(rows[3].IsValid);
        var error = Assert.Single(rows[2].Errors);
        Assert.Equal(ImportErrorCodes.DuplicateInFile, error.MessageKey);
        Assert.Equal([2], error.Args);
    }

    [Fact]
    public void Duplicates_compare_the_normalized_value()
    {
        var rows = new[] { Row("٠١٠٠", 2), Row("0100", 3) };
        ImportRows.MarkDuplicates(rows, "x", ImportRowContext.LatinDigits);
        Assert.False(rows[1].IsValid);
    }

    private static ImportRowContext Tap(ImportRowContext row, Action<ImportRowContext> action)
    {
        action(row);
        return row;
    }
}
