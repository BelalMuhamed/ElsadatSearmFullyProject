using Application.Common.Import;
using Infrastructure.Services.Inventory;
using Xunit;
using P = Infrastructure.Services.Inventory.ProductImportDefinition;

namespace Application.UnitTests.Import;

/// <summary>Reading one row of the products import (contract M4 §2.1, D131). <c>Parse</c> never reads the database.</summary>
public class ProductImportDefinitionTests
{
    private static readonly ProductImportDefinition Definition = new(context: null!);

    private static ImportRowContext Row(
        string? code = "nl-200", string? nameAr = "خلاط نايل", string? category = "خلاطات",
        string? price = "520", string? points = "8", string? minStock = null)
        => new(2, new Dictionary<string, string?>
        {
            [P.CodeColumn] = code,
            [P.NameArColumn] = nameAr,
            [P.NameEnColumn] = null,
            [P.CategoryColumn] = category,
            [P.SellingPriceColumn] = price,
            [P.PointsColumn] = points,
            [P.MinStockColumn] = minStock,
        });

    [Fact]
    public void A_good_row_is_read_with_the_code_upper_case_and_no_minimum_as_zero()
    {
        var product = Definition.Parse(Row());

        Assert.NotNull(product);
        Assert.Equal("NL-200", product.Code);
        Assert.Equal(520m, product.SellingPrice);
        Assert.Equal(8, product.PointsPerUnit);
        Assert.Equal(0m, product.MinStockPerWarehouse);
    }

    [Fact]
    public void Arabic_digits_and_a_fractional_minimum_are_read()
    {
        var product = Definition.Parse(Row(price: "١٬٢٠٠", minStock: "12.5"));

        Assert.NotNull(product);
        Assert.Equal(1200m, product.SellingPrice);
        Assert.Equal(12.5m, product.MinStockPerWarehouse);
    }

    [Fact]
    public void A_code_with_a_space_is_refused()
    {
        var row = Row(code: "NL 200");

        Assert.Null(Definition.Parse(row));
        Assert.Contains(row.Errors, e => e.Column == P.CodeColumn && e.MessageKey == "Product.InvalidCode");
    }

    [Theory]
    [InlineData("-1", "8")]
    [InlineData("520", "-2")]
    [InlineData("520", "2.5")]
    [InlineData("abc", "8")]
    public void A_negative_or_wrong_number_is_refused(string price, string points)
    {
        var row = Row(price: price, points: points);

        Assert.Null(Definition.Parse(row));
        Assert.False(row.IsValid);
    }
}
