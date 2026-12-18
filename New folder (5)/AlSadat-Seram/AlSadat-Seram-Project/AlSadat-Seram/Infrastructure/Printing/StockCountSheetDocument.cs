using Application.Common;
using Application.DTOs.Inventory;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace Infrastructure.Printing;

/// <summary>The texts of the count sheet, already in the print language.</summary>
/// <param name="Warehouse">«المخزن».</param>
/// <param name="StartedAt">«بدأ».</param>
/// <param name="Code">«الكود».</param>
/// <param name="Product">«المنتج».</param>
/// <param name="Counted">«الفعلي».</param>
/// <param name="Note">«ملاحظة».</param>
/// <param name="CountedBy">«اللي عدّ».</param>
public sealed record StockCountSheetLabels(
    string Warehouse, string StartedAt, string Code, string Product, string Counted, string Note, string CountedBy);

/// <summary>
/// The sheet people count on, A4 (contract M4 §1.9): products with an empty box each. It never shows
/// the book quantity, so nobody copies it (blind count, D128).
/// </summary>
internal sealed class StockCountSheetDocument(PrintContext context, StockCountDto count, StockCountSheetLabels labels)
    : PrintDocumentBase(context)
{
    private const float BlockGap = 8;
    private const float IndexWidth = 32;
    private const float CodeWeight = 1.4f;
    private const float ProductWeight = 4;
    private const float CountedWeight = 1.2f;
    private const float NoteWeight = 2.4f;
    private const float RowHeight = 24;
    private const float BoxRule = 0.75f;
    private const float SignatureGap = 36;
    private const string DateFormat = "dd / MM / yyyy HH:mm";

    /// <inheritdoc />
    protected override void ComposeBody(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().PaddingBottom(BlockGap).Row(row =>
            {
                row.RelativeItem().Element(c => FormField(c, labels.Warehouse, count.WarehouseName));
                row.RelativeItem().Element(c => FormField(c, labels.StartedAt,
                    Context.Digits(CompanyClock.ToLocal(count.StartedAt).ToString(DateFormat, CultureInfo.InvariantCulture))));
            });

            column.Item().Table(grid =>
            {
                grid.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(IndexWidth);
                    columns.RelativeColumn(CodeWeight);
                    columns.RelativeColumn(ProductWeight);
                    columns.RelativeColumn(CountedWeight);
                    columns.RelativeColumn(NoteWeight);
                });

                grid.Header(header =>
                {
                    foreach (var text in new[] { "#", labels.Code, labels.Product, labels.Counted, labels.Note })
                        FormCell(header.Cell().Background(Colors.Grey.Lighten3), text, bold: true);
                });

                for (var i = 0; i < count.Lines.Count; i++)
                {
                    var line = count.Lines[i];
                    FormCell(grid.Cell().MinHeight(RowHeight), Context.FormatNumber(i + 1));
                    FormCell(grid.Cell(), Context.Ltr(line.Code));
                    FormCell(grid.Cell(), line.Name);
                    grid.Cell().Border(BoxRule);
                    grid.Cell().Border(BoxRule);
                }
            });

            column.Item().ShowEntire().PaddingTop(SignatureGap).Row(row =>
            {
                row.Spacing(SignatureGap);
                row.RelativeItem().Element(c => FormSignature(c, labels.CountedBy));
                row.RelativeItem();
            });
        });
    }
}
