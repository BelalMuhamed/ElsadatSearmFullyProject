using Application.Common.Import;
using Infrastructure.Services.Inventory;
using Xunit;
using D = Infrastructure.Services.Inventory.OpeningStockImportDefinition;

namespace Application.UnitTests.Import;

/// <summary>Reading one row of the opening-stock import (contract M4 §1.10). <c>Parse</c> never reads the database.</summary>
public class OpeningStockImportDefinitionTests
{
    private static readonly D Definition = new(null!, null!, null!, TimeProvider.System, warehouseId: 1, warehouseName: "مخزن");

    private static ImportRowContext Row(string? code = "nl-200", string? quantity = "24", string? unitCost = "400")
        => new(2, new Dictionary<string, string?>
        {
            [D.CodeColumn] = code,
            [D.QuantityColumn] = quantity,
            [D.UnitCostColumn] = unitCost,
        });

    [Fact]
    public void A_good_row_is_read_with_the_code_upper_case()
    {
        var row = Definition.Parse(Row(quantity: "12.5", unitCost: "0"));

        Assert.NotNull(row);
        Assert.Equal("NL-200", row.Code);
        Assert.Equal(12.5m, row.Quantity);
        Assert.Equal(0m, row.UnitCost);
    }

    [Theory]
    [InlineData("0", "400", D.QuantityColumn)]
    [InlineData("-3", "400", D.QuantityColumn)]
    [InlineData("24", "-1", D.UnitCostColumn)]
    public void A_quantity_of_zero_or_less_or_a_negative_cost_is_refused(string quantity, string unitCost, string column)
    {
        var row = Row(quantity: quantity, unitCost: unitCost);

        Assert.Null(Definition.Parse(row));
        Assert.Contains(row.Errors, e => e.Column == column && e.MessageKey == ImportErrorCodes.OutOfRange);
    }
}
