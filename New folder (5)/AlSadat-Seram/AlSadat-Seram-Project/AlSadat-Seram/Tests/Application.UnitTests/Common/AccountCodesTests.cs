using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Dotted account codes (D9, contract M3 §1.2) — pure, no DB.</summary>
public class AccountCodesTests
{
    [Theory]
    [InlineData("1", "0001")]
    [InlineData("1.1.10", "0001.0001.0010")]
    [InlineData("5.4.1", "0005.0004.0001")]
    [InlineData("1.1.2.9999", "0001.0001.0002.9999")]
    public void Sort_key_pads_every_segment(string code, string expected)
        => Assert.Equal(expected, AccountCodes.SortKey(code));

    [Fact]
    public void Sort_key_orders_numerically_not_alphabetically()
    {
        var codes = new[] { "1.10", "1.2", "1.1.3", "2", "1.1" };

        var sorted = codes.OrderBy(AccountCodes.SortKey, StringComparer.Ordinal).ToList();

        Assert.Equal(["1.1", "1.1.3", "1.2", "1.10", "2"], sorted);
    }

    [Theory]
    [InlineData("1..2")]
    [InlineData("1.a")]
    [InlineData("1.0")]
    [InlineData("1.10000")]
    public void Sort_key_refuses_a_bad_code(string code)
        => Assert.Throws<ArgumentException>(() => AccountCodes.SortKey(code));

    [Fact]
    public void First_child_is_dot_one()
        => Assert.Equal("1.1.4.1", AccountCodes.NextChildCode("1.1.4", []));

    [Fact]
    public void Next_child_follows_the_largest_sibling_not_the_count()
        => Assert.Equal("5.3.8", AccountCodes.NextChildCode("5.3", ["5.3.1", "5.3.7", "5.3.2"]));

    [Fact]
    public void Next_child_compares_numbers_not_text()
        => Assert.Equal("1.1.2.11", AccountCodes.NextChildCode("1.1.2", ["1.1.2.9", "1.1.2.10"]));

    [Fact]
    public void A_full_parent_refuses_another_child()
        => Assert.Throws<InvalidOperationException>(() => AccountCodes.NextChildCode("1.1.2", ["1.1.2.9999"]));
}
