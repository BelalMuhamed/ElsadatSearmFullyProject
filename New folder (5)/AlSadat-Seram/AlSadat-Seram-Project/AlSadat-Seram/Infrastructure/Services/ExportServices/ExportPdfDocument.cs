using System.Globalization;
using Application.DTOs.Export;
using Infrastructure.Printing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Services.ExportServices;

/// <summary>
/// An <see cref="ExportTable"/> as a PDF on the shared print base (F10, F12): the filters, then a
/// table whose header repeats on every page, numbers in the print language's digits, and sums
/// under the total columns. More than <see cref="PortraitMaxColumns"/> columns turn the page sideways.
/// </summary>
internal sealed class ExportPdfDocument(PrintContext context, ExportTable table, string totalLabel) : PrintDocumentBase(context)
{
    private const int PortraitMaxColumns = 6;
    /// <summary>Text, and a date with its time, which would break over three lines in a narrow column.</summary>
    private const float WideColumnWeight = 2;
    private const float OtherColumnWeight = 1;
    private const float CellPaddingVertical = 3;
    private const float CellPaddingHorizontal = 6;
    private const float RowRule = 0.5f;
    private const float FiltersGap = 6;
    private const string FiltersSeparator = " · ";
    private const string DateFormat = "dd / MM / yyyy";
    private const string DateTimeFormat = "dd / MM / yyyy HH:mm";

    /// <inheritdoc />
    protected override bool Landscape => table.Columns.Count > PortraitMaxColumns;

    /// <inheritdoc />
    protected override void ComposeBody(IContainer container)
    {
        container.Column(column =>
        {
            if (table.Filters.Count > 0)
                column.Item().PaddingBottom(FiltersGap)
                    .Text(string.Join(FiltersSeparator, table.Filters.Select(f => $"{f.Label}: {f.Value}")));

            column.Item().Table(grid =>
            {
                grid.ColumnsDefinition(columns =>
                {
                    foreach (var definition in table.Columns)
                        columns.RelativeColumn(definition.Kind is ExportColumnKind.Text or ExportColumnKind.DateTime ? WideColumnWeight : OtherColumnWeight);
                });

                grid.Header(header =>
                {
                    foreach (var definition in table.Columns)
                        Align(header.Cell().Background(Colors.Grey.Lighten3).BorderBottom(RowRule)
                                .PaddingVertical(CellPaddingVertical).PaddingHorizontal(CellPaddingHorizontal), definition)
                            .Text(definition.Header).Bold();
                });

                foreach (var row in table.Rows)
                    for (var i = 0; i < table.Columns.Count; i++)
                        Cell(grid.Cell(), table.Columns[i], Format(table.Columns[i], row[i]), bold: false);

                ComposeTotals(grid);
            });
        });
    }

    private void ComposeTotals(TableDescriptor grid)
    {
        var columns = table.Columns;
        if (table.Rows.Count == 0 || !columns.Any(c => c.Total && ExportValues.IsNumeric(c.Kind)))
            return;

        var labelPlaced = false;
        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            string text;
            if (column.Total && ExportValues.IsNumeric(column.Kind))
                text = Context.FormatNumber(table.Rows.Where(r => r[i] is not null).Sum(r => ExportValues.AsNumber(r[i]!, column)));
            else if (!labelPlaced)
            {
                text = totalLabel;
                labelPlaced = true;
            }
            else
                text = string.Empty;

            Cell(grid.Cell().BorderTop(RowRule), column, text, bold: true);
        }
    }

    private void Cell(IContainer cell, ExportColumn column, string text, bool bold)
    {
        var padded = cell.BorderBottom(RowRule).BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(CellPaddingVertical).PaddingHorizontal(CellPaddingHorizontal);
        var span = Align(padded, column).Text(text);
        if (bold)
            span.Bold();
    }

    /// <summary>Numbers sit on the end side of their column (left in Arabic), header included.</summary>
    private IContainer Align(IContainer container, ExportColumn column)
        => !ExportValues.IsNumeric(column.Kind) ? container
            : Context.IsArabic ? container.AlignLeft() : container.AlignRight();

    private string Format(ExportColumn column, object? value)
    {
        if (value is null)
            return string.Empty;

        return column.Kind switch
        {
            ExportColumnKind.Text => TextValue(ExportValues.AsText(value)),
            ExportColumnKind.Integer or ExportColumnKind.Money or ExportColumnKind.Quantity => Context.FormatNumber(ExportValues.AsNumber(value, column)),
            ExportColumnKind.Date => Context.Digits(ExportValues.AsDate(value, column).ToString(DateFormat, CultureInfo.InvariantCulture)),
            ExportColumnKind.DateTime => Context.Digits(CompanyClock.ToLocal(ExportValues.AsDateTime(value, column))
                .ToString(DateTimeFormat, CultureInfo.InvariantCulture)),
            _ => throw new ArgumentOutOfRangeException(nameof(column), column.Kind, null)
        };
    }

    /// <summary>Latin-only text (codes, phones) keeps its own order inside an Arabic page.</summary>
    private string TextValue(string text) => text.Any(IsArabicLetter) ? text : Context.Ltr(text);

    private static bool IsArabicLetter(char c) => c is >= '؀' and <= 'ۿ';
}
