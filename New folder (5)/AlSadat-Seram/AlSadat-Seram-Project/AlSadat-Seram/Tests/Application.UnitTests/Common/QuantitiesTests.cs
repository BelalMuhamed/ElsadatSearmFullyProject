using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>A document line's quantity (D124): above zero, three decimals at most.</summary>
public class QuantitiesTests
{
    [Theory]
    [InlineData("1", true)]
    [InlineData("0.001", true)]
    [InlineData("12.500", true)]
    [InlineData("999999999", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("1.2345", false)]
    [InlineData("1000000000", false)]
    public void Line_quantity_rules(string quantity, bool valid)
        => Assert.Equal(valid, Quantities.IsValidLine(decimal.Parse(quantity, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void A_missing_quantity_is_not_valid() => Assert.False(Quantities.IsValidLine(null));

    [Theory]
    [InlineData("0", true)]
    [InlineData("12.125", true)]
    [InlineData("-1", false)]
    [InlineData("1.2345", false)]
    public void A_counted_quantity_may_be_zero(string quantity, bool valid)
        => Assert.Equal(valid, Quantities.IsValidCount(decimal.Parse(quantity, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("60.000", "60")]
    [InlineData("12.500", "12.5")]
    public void Messages_drop_trailing_zeros(string quantity, string text)
        => Assert.Equal(text, Quantities.Format(decimal.Parse(quantity, System.Globalization.CultureInfo.InvariantCulture)));
}
