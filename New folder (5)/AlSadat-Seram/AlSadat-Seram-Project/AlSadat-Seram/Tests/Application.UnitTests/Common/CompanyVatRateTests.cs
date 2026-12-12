using Domain.Entities.Settings;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>The company's VAT rate (D10, contract M3 §2.5).</summary>
public class CompanyVatRateTests
{
    [Theory]
    [InlineData("0", true)]
    [InlineData("14", true)]
    [InlineData("100", true)]
    [InlineData("12.75", true)]
    [InlineData("-0.01", false)]
    [InlineData("100.01", false)]
    [InlineData("14.125", false)]
    public void Rate_is_0_to_100_with_two_decimals(string rate, bool valid)
        => Assert.Equal(valid, CompanyProfile.IsValidVatRate(decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void A_new_profile_starts_at_14_percent()
        => Assert.Equal(14m, new CompanyProfile().VatRate);
}
