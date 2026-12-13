using System.Globalization;
using Application.DTOs.FinanceDtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Printing;

/// <summary>The texts of the statement print, already in the print language.</summary>
/// <param name="Account">«الحساب».</param>
/// <param name="Period">«الفترة».</param>
/// <param name="PeriodValue">«من 2026-10-01 لحد 2026-10-19».</param>
/// <param name="Opening">«رصيد أول المدة».</param>
/// <param name="Totals">«الإجماليات».</param>
/// <param name="Closing">«الرصيد في الآخر».</param>
/// <param name="Columns">Column headers by <see cref="AccountStatementColumns"/> key.</param>
public sealed record AccountStatementLabels(
    string Account,
    string Period,
    string PeriodValue,
    string Opening,
    string Totals,
    string Closing,
    IReadOnlyDictionary<string, string> Columns);

/// <summary>
/// An account's statement on A4 (contract M3 §2.2): the account and period, the opening balance,
/// one row per posted line with its running balance, then the totals and the closing balance.
/// The account column shows only for a parent account, whose statement covers its sub-accounts.
/// </summary>
internal sealed class AccountStatementDocument(PrintContext context, AccountStatementDto statement, AccountStatementLabels labels)
    : PrintDocumentBase(context)
{
    private const float CellPaddingVertical = 3;
    private const float CellPaddingHorizontal = 4;
    private const float RowRule = 0.5f;
    private const float BlockGap = 6;
    private const float DateWeight = 1.2f;
    private const float NumberWeight = 1.1f;
    private const float AmountWeight = 1.2f;
    private const float AccountWeight = 2;
    private const float DescriptionWeight = 3;
    private const string DateFormat = "dd / MM / yyyy";
    private const string Separator = " · ";

    private bool ShowAccount => !statement.Account.IsLeaf;

    /// <inheritdoc />
    protected override void ComposeBody(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().PaddingBottom(BlockGap).Text(
                $"{labels.Account}: {Context.Ltr(statement.Account.Code)} {statement.Account.Name}{Separator}{labels.Period}: {Context.Digits(labels.PeriodValue)}");

            column.Item().Table(grid =>
            {
                grid.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(DateWeight);
                    columns.RelativeColumn(NumberWeight);
                    if (ShowAccount)
                        columns.RelativeColumn(AccountWeight);
                    columns.RelativeColumn(DescriptionWeight);
                    columns.RelativeColumn(AmountWeight);
                    columns.RelativeColumn(AmountWeight);
                    columns.RelativeColumn(AmountWeight);
                });

                grid.Header(header =>
                {
                    foreach (var key in Keys())
                        Cell(header.Cell().Background(Colors.Grey.Lighten3), key, labels.Columns[key], bold: true);
                });

                Row(grid, string.Empty, string.Empty, string.Empty, labels.Opening, null, null, statement.OpeningBalance, bold: true);

                foreach (var line in statement.Lines.Items)
                    Row(grid,
                        Context.Digits(line.EntryDate.ToString(DateFormat, CultureInfo.InvariantCulture)),
                        Context.Ltr(line.EntryNumber),
                        $"{Context.Ltr(line.AccountCode)} {line.AccountName}",
                        line.Description ?? string.Empty,
                        line.Debit, line.Credit, line.Balance, bold: false);

                Row(grid, string.Empty, string.Empty, string.Empty, labels.Totals, statement.TotalDebit, statement.TotalCredit, null, bold: true);
                Row(grid, string.Empty, string.Empty, string.Empty, labels.Closing, null, null, statement.ClosingBalance, bold: true);
            });
        });
    }

    private IEnumerable<string> Keys()
    {
        yield return AccountStatementColumns.EntryDate;
        yield return AccountStatementColumns.EntryNumber;
        if (ShowAccount)
            yield return AccountStatementColumns.Account;
        yield return AccountStatementColumns.Description;
        yield return AccountStatementColumns.Debit;
        yield return AccountStatementColumns.Credit;
        yield return AccountStatementColumns.Balance;
    }

    private void Row(TableDescriptor grid, string date, string number, string account, string description,
        decimal? debit, decimal? credit, decimal? balance, bool bold)
    {
        Cell(grid.Cell(), AccountStatementColumns.EntryDate, date, bold);
        Cell(grid.Cell(), AccountStatementColumns.EntryNumber, number, bold);
        if (ShowAccount)
            Cell(grid.Cell(), AccountStatementColumns.Account, account, bold);
        Cell(grid.Cell(), AccountStatementColumns.Description, description, bold);
        Cell(grid.Cell(), AccountStatementColumns.Debit, Amount(debit), bold);
        Cell(grid.Cell(), AccountStatementColumns.Credit, Amount(credit), bold);
        Cell(grid.Cell(), AccountStatementColumns.Balance, Amount(balance), bold);
    }

    private string Amount(decimal? value) => value is { } amount ? Context.FormatNumber(amount) : string.Empty;

    private void Cell(IContainer cell, string key, string text, bool bold)
    {
        var padded = cell.BorderBottom(RowRule).BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(CellPaddingVertical).PaddingHorizontal(CellPaddingHorizontal);
        // Amounts sit on the end side of their column (left in Arabic), header included.
        var aligned = key is AccountStatementColumns.Debit or AccountStatementColumns.Credit or AccountStatementColumns.Balance
            ? Context.IsArabic ? padded.AlignLeft() : padded.AlignRight()
            : padded;
        var span = aligned.Text(text);
        if (bold)
            span.Bold();
    }
}
