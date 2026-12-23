using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Printing;

/// <summary>A «label: value» of a form's head, already in the print language.</summary>
internal sealed record PaperField(string Label, string Value);

/// <summary>A row of a priced form.</summary>
/// <param name="Discount">Null on a form without a discount column.</param>
internal sealed record PricedPaperLine(string Code, string Name, decimal Quantity, decimal UnitPrice, decimal? Discount, decimal Amount);

/// <summary>A row under a priced form's table.</summary>
internal sealed record PaperTotal(string Label, decimal Amount, bool IsMain = false);

/// <summary>The column titles of a priced form.</summary>
/// <param name="Discount">Null leaves the discount column out.</param>
internal sealed record PricedPaperLabels(string Code, string Product, string Quantity, string UnitPrice, string? Discount, string Amount);

/// <summary>A purchase invoice or return as it is printed.</summary>
/// <param name="Mark">«مسودة» or «ملغاة» across the top; null for a confirmed one.</param>
internal sealed record PricedPaper(
    string? Mark, IReadOnlyList<PaperField> Fields, PricedPaperLabels Labels, IReadOnlyList<PricedPaperLine> Lines,
    IReadOnlyList<PaperTotal> Totals, IReadOnlyList<PaperField> Notes);

/// <summary>A purchase invoice or a purchase return on A4, with prices (contract M6 §2.8).</summary>
internal sealed class PricedPurchaseDocument(PrintContext context, PricedPaper paper) : PurchaseDocumentBase(context)
{
    private const float ProductWeight = 3.4f;
    private const float MoneyWeight = 1.3f;
    private const float TotalsWidth = 220;

    /// <inheritdoc />
    protected override void ComposeBody(IContainer container)
        => container.Column(column =>
        {
            ComposeHead(column, paper.Mark, paper.Fields);
            column.Item().Element(ComposeLines);
            column.Item().ShowEntire().PaddingTop(BlockGap).AlignEnd(Context).Width(TotalsWidth).Column(totals =>
            {
                foreach (var total in paper.Totals)
                    totals.Item().Row(row =>
                    {
                        FormCell(row.RelativeItem(), total.Label, total.IsMain);
                        FormCell(row.RelativeItem(), Context.FormatNumber(total.Amount), total.IsMain, atEnd: true);
                    });
            });
            foreach (var note in paper.Notes)
                column.Item().PaddingTop(BlockGap).Element(c => FormField(c, note.Label, note.Value));
        });

    private void ComposeLines(IContainer container)
        => container.Table(grid =>
        {
            var labels = paper.Labels;
            grid.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(IndexWidth);
                columns.RelativeColumn(CodeWeight);
                columns.RelativeColumn(ProductWeight);
                columns.RelativeColumn(QuantityWeight);
                columns.RelativeColumn(MoneyWeight);
                if (labels.Discount is not null)
                    columns.RelativeColumn(MoneyWeight);
                columns.RelativeColumn(MoneyWeight);
            });
            grid.Header(header =>
            {
                HeaderCell(header.Cell(), "#");
                HeaderCell(header.Cell(), labels.Code);
                HeaderCell(header.Cell(), labels.Product);
                HeaderCell(header.Cell(), labels.Quantity, atEnd: true);
                HeaderCell(header.Cell(), labels.UnitPrice, atEnd: true);
                if (labels.Discount is not null)
                    HeaderCell(header.Cell(), labels.Discount, atEnd: true);
                HeaderCell(header.Cell(), labels.Amount, atEnd: true);
            });
            for (var i = 0; i < paper.Lines.Count; i++)
            {
                var line = paper.Lines[i];
                FormCell(grid.Cell(), Context.FormatNumber(i + 1));
                FormCell(grid.Cell(), Context.Ltr(line.Code));
                FormCell(grid.Cell(), line.Name);
                FormCell(grid.Cell(), Context.FormatQuantity(line.Quantity), atEnd: true);
                FormCell(grid.Cell(), Context.FormatNumber(line.UnitPrice), atEnd: true);
                if (labels.Discount is not null)
                    FormCell(grid.Cell(), Context.FormatNumber(line.Discount ?? 0m), atEnd: true);
                FormCell(grid.Cell(), Context.FormatNumber(line.Amount), atEnd: true);
            }
        });
}

/// <summary>A row of a warehouse slip.</summary>
internal sealed record SlipPaperLine(string Code, string Name, decimal Quantity);

/// <summary>What enters or leaves one warehouse, as it is printed: no prices.</summary>
/// <param name="Mark">«ملغاة» across the top; null otherwise.</param>
/// <param name="Signatures">Who hands over, then who receives.</param>
internal sealed record SlipPaper(
    string? Mark, IReadOnlyList<PaperField> Fields, string CodeLabel, string ProductLabel, string QuantityLabel, string TotalLabel,
    IReadOnlyList<SlipPaperLine> Lines, (string DeliveredBy, string ReceivedBy) Signatures);

/// <summary>A receipt or an issue slip of one warehouse on A4, with two signature boxes (contract M6 §2.8).</summary>
internal sealed class WarehouseSlipDocument(PrintContext context, SlipPaper paper) : PurchaseDocumentBase(context)
{
    private const float ProductWeight = 4;
    private const float SignatureGap = 36;

    /// <inheritdoc />
    protected override void ComposeBody(IContainer container)
        => container.Column(column =>
        {
            ComposeHead(column, paper.Mark, paper.Fields);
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
                    HeaderCell(header.Cell(), "#");
                    HeaderCell(header.Cell(), paper.CodeLabel);
                    HeaderCell(header.Cell(), paper.ProductLabel);
                    HeaderCell(header.Cell(), paper.QuantityLabel, atEnd: true);
                });
                for (var i = 0; i < paper.Lines.Count; i++)
                {
                    var line = paper.Lines[i];
                    FormCell(grid.Cell(), Context.FormatNumber(i + 1));
                    FormCell(grid.Cell(), Context.Ltr(line.Code));
                    FormCell(grid.Cell(), line.Name);
                    FormCell(grid.Cell(), Context.FormatQuantity(line.Quantity), atEnd: true);
                }
                FormCell(grid.Cell().ColumnSpan(3), paper.TotalLabel, bold: true);
                FormCell(grid.Cell(), Context.FormatQuantity(paper.Lines.Sum(l => l.Quantity)), bold: true, atEnd: true);
            });
            // A page break never separates a label from its signature line.
            column.Item().ShowEntire().PaddingTop(SignatureGap).Row(row =>
            {
                row.Spacing(SignatureGap);
                row.RelativeItem().Element(c => FormSignature(c, paper.Signatures.DeliveredBy));
                row.RelativeItem().Element(c => FormSignature(c, paper.Signatures.ReceivedBy));
            });
        });
}

/// <summary>What the purchase forms share: the mark, the head in two columns, and the header cells.</summary>
internal abstract class PurchaseDocumentBase(PrintContext context) : PrintDocumentBase(context)
{
    protected const float BlockGap = 8;
    protected const float IndexWidth = 28;
    protected const float CodeWeight = 1.4f;
    protected const float QuantityWeight = 1;

    private const int FieldsPerRow = 2;
    private const float MarkSize = 18;
    private const float MarkRule = 1.5f;
    private const float MarkGap = 4;

    /// <summary>The mark in a frame, then the fields two in a row.</summary>
    protected static void ComposeHead(ColumnDescriptor column, string? mark, IReadOnlyList<PaperField> fields)
    {
        if (mark is not null)
            column.Item().PaddingBottom(BlockGap).AlignCenter().Border(MarkRule).PaddingHorizontal(BlockGap * 3).PaddingBottom(MarkGap).Text(mark).Bold().FontSize(MarkSize);
        foreach (var pair in fields.Chunk(FieldsPerRow))
            column.Item().Row(row =>
            {
                foreach (var field in pair)
                    row.RelativeItem().Element(c => FormField(c, field.Label, field.Value));
            });
        column.Item().PaddingBottom(BlockGap);
    }

    protected void HeaderCell(IContainer cell, string text, bool atEnd = false)
        => FormCell(cell.Background(Colors.Grey.Lighten3), text, bold: true, atEnd: atEnd);
}

/// <summary>Alignment by the reading direction.</summary>
internal static class PaperAlignment
{
    /// <summary>The side a line ends at: left in Arabic, right in English.</summary>
    public static IContainer AlignEnd(this IContainer container, PrintContext context)
        => context.IsArabic ? container.AlignLeft() : container.AlignRight();
}
