using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Phone numbers of customers, suppliers and plumbers (contract M5 §1.1).</summary>
public class PhoneNumbersTests
{
    [Theory]
    [InlineData("01001234567", "01001234567")]
    [InlineData(" 0100 123-4567 ", "01001234567")]
    [InlineData("٠١٠٠١٢٣٤٥٦٧", "01001234567")]
    [InlineData("+201001234567", "01001234567")]
    [InlineData("00201001234567", "01001234567")]
    [InlineData("201001234567", "01001234567")]
    [InlineData("+20 01001234567", "01001234567")]
    [InlineData("\u202A+20 100 123 4567\u202C", "01001234567")]
    [InlineData("+20 2 23456789", "0223456789")]
    [InlineData(null, "")]
    public void A_number_is_stored_in_one_form(string? written, string stored)
        => Assert.Equal(stored, PhoneNumbers.Normalize(written));

    [Theory]
    [InlineData("01001234567", true)]
    [InlineData("01112233445", true)]
    [InlineData("01234567890", true)]
    [InlineData("01512345678", true)]
    [InlineData("01312345678", false)]   // no such mobile prefix
    [InlineData("0100123456", false)]    // a digit short
    [InlineData("010012345678", false)]  // a digit long
    [InlineData("0100123456a", false)]
    [InlineData("", false)]
    public void A_mobile_number_has_11_digits_and_a_known_prefix(string number, bool valid)
        => Assert.Equal(valid, PhoneNumbers.IsMobile(number));

    [Theory]
    [InlineData("01001234567", true)]
    [InlineData("0223456789", true)]     // Cairo
    [InlineData("0482345678", true)]     // Monufia
    [InlineData("034567890", true)]      // Alexandria, 9 digits
    [InlineData("0100123456", false)]    // a mobile missing a digit is not a landline
    [InlineData("23456789", false)]      // no area code
    [InlineData("0023456789", false)]
    [InlineData("", false)]
    public void A_supplier_may_have_a_landline(string number, bool valid)
        => Assert.Equal(valid, PhoneNumbers.IsMobileOrLandline(number));

    [Theory]
    [InlineData("0100 123", "0100123")]
    [InlineData("٠١٠٠", "0100")]
    [InlineData("+20 100", "0100")]
    [InlineData("0020100", "0100")]
    [InlineData("2012", "2012")]         // may be the middle of a number
    [InlineData("النور", null)]
    [InlineData("محل 12", null)]
    [InlineData(" ", null)]
    public void A_search_looks_inside_numbers_only_when_it_is_one(string typed, string? digits)
        => Assert.Equal(digits, PhoneNumbers.SearchText(typed));
}
