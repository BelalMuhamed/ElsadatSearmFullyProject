using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Stock levels and product codes (contract M4 §1.3, §2.4, D128).</summary>
public class InventoryRulesTests
{
    [Theory]
    [InlineData(null, 20.0, StockLevel.NotStocked)]
    [InlineData(0.0, 20.0, StockLevel.Out)]
    [InlineData(0.0, 0.0, StockLevel.Out)]
    [InlineData(19.5, 20.0, StockLevel.Critical)]
    [InlineData(20.0, 20.0, StockLevel.Near)]
    [InlineData(25.0, 20.0, StockLevel.Near)]
    [InlineData(25.001, 20.0, StockLevel.Safe)]
    [InlineData(1.0, 0.0, StockLevel.Safe)]
    public void A_quantity_gets_its_level_against_the_minimum(double? quantity, double minimum, StockLevel expected)
        => Assert.Equal(expected, StockLevels.Of((decimal?)quantity, (decimal)minimum));

    [Theory]
    [InlineData(" nl-200 ", "NL-200")]
    [InlineData("Ab9", "AB9")]
    public void A_code_is_stored_trimmed_and_upper_case(string code, string expected)
        => Assert.Equal(expected, ProductCodes.Normalize(code));

    [Theory]
    [InlineData("NL-200", true)]
    [InlineData("nl-200", true)]
    [InlineData("NL 200", false)]
    [InlineData("NL_200", false)]
    [InlineData("خلاط", false)]
    [InlineData("   ", false)]
    public void A_code_has_only_letters_digits_and_dashes(string code, bool valid)
        => Assert.Equal(valid, ProductCodes.IsValid(code));
}
