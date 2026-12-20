using Application.Common.Import;
using Application.DTOs.Parties;
using Infrastructure.Services.Parties;
using Xunit;
using D = Infrastructure.Services.Parties.OpeningBalanceImportDefinition;

namespace Application.UnitTests.Import;

/// <summary>Reading one row of the opening balances (contract M5 §1.8). <c>Parse</c> never reads the database.</summary>
public class OpeningBalanceImportDefinitionTests
{
    private static D Definition(OpeningBalanceParty party) => new(null!, null!, null!, null!, TimeProvider.System, party);

    private static ImportRowContext Row(string? amount, string? side, string? points = null)
    {
        var row = new ImportRowContext(2, new Dictionary<string, string?>
        {
            [PartyImport.PhoneColumn] = "01001234567",
            [D.AmountColumn] = amount,
            [D.SideColumn] = side,
            [D.PointsColumn] = points
        });
        if (side is not null)
            row.SetOption(D.SideColumn, side);
        return row;
    }

    [Theory]
    [InlineData(OpeningBalanceParty.Customers, D.CustomerOwes, 1500.25, 0)]
    [InlineData(OpeningBalanceParty.Customers, D.CustomerCredit, 0, 1500.25)]
    [InlineData(OpeningBalanceParty.Suppliers, D.SupplierCredit, 0, 1500.25)]
    [InlineData(OpeningBalanceParty.Suppliers, D.SupplierOwes, 1500.25, 0)]
    public void Who_owes_us_is_debit_and_whom_we_owe_is_credit(OpeningBalanceParty party, string side, double debit, double credit)
    {
        var row = Definition(party).Parse(Row("1,500.25", side));

        Assert.NotNull(row);
        Assert.Equal(((decimal)debit, (decimal)credit), (row.Debit, row.Credit));
    }

    [Fact]
    public void A_customer_may_start_with_points_only()
    {
        var row = Definition(OpeningBalanceParty.Customers).Parse(Row(null, null, "350"));

        Assert.NotNull(row);
        Assert.Equal((0m, 0m, 350), (row.Debit, row.Credit, row.Points));
    }

    [Theory]
    [InlineData("500", null, null, D.SideColumn, "OpeningBalance.DirectionRequired")]
    [InlineData(null, D.CustomerOwes, "10", D.AmountColumn, "OpeningBalance.AmountRequired")]
    [InlineData(null, null, null, D.AmountColumn, "OpeningBalance.Empty")]
    [InlineData("10.555", D.CustomerOwes, null, D.AmountColumn, ImportErrorCodes.TooManyMoneyDecimals)]
    [InlineData("0", D.CustomerOwes, null, D.AmountColumn, ImportErrorCodes.OutOfRange)]
    [InlineData("-5", D.CustomerOwes, null, D.AmountColumn, ImportErrorCodes.OutOfRange)]
    [InlineData(null, null, "-5", D.PointsColumn, ImportErrorCodes.OutOfRange)]
    public void A_half_filled_or_wrong_row_is_refused(string? amount, string? side, string? points, string column, string key)
    {
        var row = Row(amount, side, points);

        Assert.Null(Definition(OpeningBalanceParty.Customers).Parse(row));
        var error = Assert.Single(row.Errors);
        Assert.Equal((column, key), (error.Column, error.MessageKey));
    }
}
