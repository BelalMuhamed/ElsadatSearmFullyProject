using System.Globalization;
using Application.DTOs.Inventory;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Printing;

/// <summary>The texts of the stock card print, already in the print language.</summary>
/// <param name="Product">«المنتج: NL-200 خلاط نايل».</param>
/// <param name="Warehouse">«المخزن: القاهرة».</param>
/// <param name="Period">«الفترة: من … لحد …».</param>
/// <param name="Opening">«رصيد أول المدة».</param>
/// <param name="Closing">«الرصيد في الآخر».</param>
/// <param name="Columns">Column headers by <see cref="StockCardColumns"/> key.</param>
public sealed record StockCardLabels(
    string Product,
    string Warehouse,
    string Period,
    string Opening,
    string Closing,
    IReadOnlyDictionary<string, string> Columns);

/// <summary>
/// A product's stock card in one warehouse on A4 (contract M4 §2.5): the opening balance, one row per
/// movement with the balance after it, then the closing balance. No cost: the print goes to the floor.
/// </summary>
internal sealed class StockCardDocument(
    PrintContext context, decimal opening, decimal closing, IReadOnlyList<StockCardLineDto> lines, StockCardLabels labels)
    : PrintDocumentBase(context)
{
    /// <summary>The printed columns, in order.</summary>
    public static IReadOnlyList<string> Keys { get; } =
    [
        StockCardColumns.OccurredAt, StockCardColumns.Type, StockCardColumns.Document,
        StockCardColumns.In, StockCardColumns.Out, StockCardColumns.Balance, StockCardColumns.By
    ];

    private const float CellPaddingVertical = 3;
    private const float CellPaddingHorizontal = 4;
    private const float RowRule = 0.5f;
    private const float BlockGap = 6;
    private const float DateWeight = 1.3f;
    private const float TypeWeight = 2.2f;
    private const float DocumentWeight = 1.3f;
    private const float QuantityWeight = 1;
    private const float ByWeight = 1.6f;
    private const string DateFormat = "dd / MM / yyyy";
    private const string Separator = " · ";

    /// <inheritdoc />
    protected override void ComposeBody(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().PaddingBottom(BlockGap).Text(
                $"{labels.Product}{Separator}{labels.Warehouse}{Separator}{Context.Digits(labels.Period)}");

            column.Item().Table(grid =>
            {
                grid.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(DateWeight);
                    columns.RelativeColumn(TypeWeight);
                    columns.RelativeColumn(DocumentWeight);
                    columns.RelativeColumn(QuantityWeight);
                    columns.RelativeColumn(QuantityWeight);
                    columns.RelativeColumn(QuantityWeight);
                    columns.RelativeColumn(ByWeight);
                });

                grid.Header(header =>
                {
                    foreach (var key in Keys)
                        Cell(header.Cell().Background(Colors.Grey.Lighten3), key, labels.Columns[key], bold: true);
                });

                Row(grid, string.Empty, labels.Opening, string.Empty, null, null, opening, string.Empty, bold: true);

                foreach (var line in lines)
                    Row(grid,
                        Context.Digits(CompanyClock.ToLocal(line.OccurredAt).ToString(DateFormat, CultureInfo.InvariantCulture)),
                        line.TypeLabel,
                        Context.Ltr(line.DocumentNumber),
                        line.In, line.Out, line.Balance,
                        line.By ?? string.Empty,
                        bold: false);

                Row(grid, string.Empty, labels.Closing, string.Empty, null, null, closing, string.Empty, bold: true);
            });
        });
    }

    private void Row(TableDescriptor grid, string date, string type, string document,
        decimal? quantityIn, decimal? quantityOut, decimal balance, string by, bool bold)
    {
        Cell(grid.Cell(), StockCardColumns.OccurredAt, date, bold);
        Cell(grid.Cell(), StockCardColumns.Type, type, bold);
        Cell(grid.Cell(), StockCardColumns.Document, document, bold);
        Cell(grid.Cell(), StockCardColumns.In, Quantity(quantityIn), bold);
        Cell(grid.Cell(), StockCardColumns.Out, Quantity(quantityOut), bold);
        Cell(grid.Cell(), StockCardColumns.Balance, Quantity(balance), bold);
        Cell(grid.Cell(), StockCardColumns.By, by, bold);
    }

    private string Quantity(decimal? value) => value is { } quantity ? Context.FormatQuantity(quantity) : string.Empty;

    private void Cell(IContainer cell, string key, string text, bool bold)
    {
        var padded = cell.BorderBottom(RowRule).BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(CellPaddingVertical).PaddingHorizontal(CellPaddingHorizontal);
        // Quantities sit on the end side of their column (left in Arabic), header included.
        var aligned = key is StockCardColumns.In or StockCardColumns.Out or StockCardColumns.Balance
            ? Context.IsArabic ? padded.AlignLeft() : padded.AlignRight()
            : padded;
        var span = aligned.Text(text);
        if (bold)
            span.Bold();
    }
}
