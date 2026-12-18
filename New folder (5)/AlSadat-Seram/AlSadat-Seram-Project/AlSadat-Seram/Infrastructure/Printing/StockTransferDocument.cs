using System.Globalization;
using Application.DTOs.Inventory;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Printing;

/// <summary>The texts of the transfer slip, already in the print language.</summary>
/// <param name="Date">«التاريخ».</param>
/// <param name="From">«من مخزن».</param>
/// <param name="To">«إلى مخزن».</param>
/// <param name="CreatedBy">«عمله».</param>
/// <param name="Note">«ملاحظة».</param>
/// <param name="Code">«الكود».</param>
/// <param name="Product">«المنتج».</param>
/// <param name="Quantity">«الكمية».</param>
/// <param name="Total">«الإجمالي».</param>
/// <param name="DeliveredBy">«المسلّم».</param>
/// <param name="ReceivedBy">«المستلم».</param>
public sealed record StockTransferLabels(
    string Date,
    string From,
    string To,
    string CreatedBy,
    string Note,
    string Code,
    string Product,
    string Quantity,
    string Total,
    string DeliveredBy,
    string ReceivedBy);

/// <summary>
/// The transfer slip on A4 (contract M4 §1.8): both warehouses, the products and quantities, and a
/// signature box for who hands over and who receives. No cost: it travels with the goods.
/// </summary>
internal sealed class StockTransferDocument(PrintContext context, StockTransferDto transfer, StockTransferLabels labels)
    : PrintDocumentBase(context)
{
    private const float CellPaddingVertical = 4;
    private const float CellPaddingHorizontal = 4;
    private const float RowRule = 0.5f;
    private const float BlockGap = 8;
    private const float IndexWidth = 28;
    private const float CodeWeight = 1.4f;
    private const float ProductWeight = 4;
    private const float QuantityWeight = 1;
    private const float SignatureGap = 36;
    private const float SignatureLineSpace = 30;
    private const string DateFormat = "dd / MM / yyyy HH:mm";

    /// <inheritdoc />
    protected override void ComposeBody(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Element(c => Field(c, labels.From, transfer.FromName));
                row.RelativeItem().Element(c => Field(c, labels.To, transfer.ToName));
            });
            column.Item().PaddingBottom(BlockGap).Row(row =>
            {
                row.RelativeItem().Element(c => Field(c, labels.Date,
                    Context.Digits(CompanyClock.ToLocal(transfer.Date).ToString(DateFormat, CultureInfo.InvariantCulture))));
                row.RelativeItem().Element(c => Field(c, labels.CreatedBy, transfer.CreatedBy ?? string.Empty));
            });

            column.Item().Table(grid =>
            {
                grid.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(IndexWidth);
                    columns.RelativeColumn(CodeWeight);
                    columns.RelativeColumn(ProductWeight);
                    columns.RelativeColumn(QuantityWeight);
                });

                grid.Header(header =>
                {
                    Cell(header.Cell().Background(Colors.Grey.Lighten3), "#", bold: true);
                    Cell(header.Cell().Background(Colors.Grey.Lighten3), labels.Code, bold: true);
                    Cell(header.Cell().Background(Colors.Grey.Lighten3), labels.Product, bold: true);
                    Cell(header.Cell().Background(Colors.Grey.Lighten3), labels.Quantity, bold: true, atEnd: true);
                });

                for (var i = 0; i < transfer.Lines.Count; i++)
                {
                    var line = transfer.Lines[i];
                    Cell(grid.Cell(), Context.FormatNumber(i + 1));
                    Cell(grid.Cell(), Context.Ltr(line.Code));
                    Cell(grid.Cell(), line.Name);
                    Cell(grid.Cell(), Context.FormatQuantity(line.Quantity), atEnd: true);
                }

                Cell(grid.Cell().ColumnSpan(3), labels.Total, bold: true);
                Cell(grid.Cell(), Context.FormatQuantity(transfer.TotalQuantity), bold: true, atEnd: true);
            });

            if (!string.IsNullOrWhiteSpace(transfer.Note))
                column.Item().PaddingTop(BlockGap).Element(c => Field(c, labels.Note, transfer.Note));

            // A page break never separates a label from its signature line.
            column.Item().ShowEntire().PaddingTop(SignatureGap).Row(row =>
            {
                row.Spacing(SignatureGap);
                row.RelativeItem().Element(c => Signature(c, labels.DeliveredBy));
                row.RelativeItem().Element(c => Signature(c, labels.ReceivedBy));
            });
        });
    }

    private static void Field(IContainer container, string label, string value)
        => container.PaddingVertical(CellPaddingVertical / 2).Text(text =>
        {
            text.Span($"{label}: ");
            text.Span(value).Bold();
        });

    private static void Signature(IContainer container, string label)
        => container.Column(column =>
        {
            column.Item().PaddingBottom(SignatureLineSpace).Text(label).Bold();
            column.Item().LineHorizontal(RowRule);
        });

    private void Cell(IContainer cell, string text, bool bold = false, bool atEnd = false)
    {
        var padded = cell.BorderBottom(RowRule).BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(CellPaddingVertical).PaddingHorizontal(CellPaddingHorizontal);
        // Quantities sit on the end side of their column (left in Arabic), header included.
        var span = (atEnd ? Context.IsArabic ? padded.AlignLeft() : padded.AlignRight() : padded).Text(text);
        if (bold)
            span.Bold();
    }
}
