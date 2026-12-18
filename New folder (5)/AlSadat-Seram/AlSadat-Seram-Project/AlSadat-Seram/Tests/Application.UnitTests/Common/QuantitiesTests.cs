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
}
