using Application.DTOs.Export;
using ClosedXML.Excel;
using Infrastructure.Printing;

namespace Infrastructure.Services.ExportServices;

/// <summary>
/// Writes an <see cref="ExportTable"/> as an .xlsx with ClosedXML (F10, D7): right-to-left in Arabic,
/// the logo, title, company + «صدّره … · التاريخ» and the filters on top, a frozen header with
/// autofilter, real numbers and dates, and sums under the total columns. Text columns are formatted
/// as text before any value is written, and text that Excel could read as a formula is quote-prefixed.
/// </summary>
internal static class ExcelExportWriter
{
    private const int TitleRow = 1;
    private const int InfoRow = 2;
    private const int FiltersRow = 3;
    private const int HeaderRow = 5;
    private const int FirstColumn = 1;
    private const double TitleFontSize = 14;
    private const double TitleRowHeight = 34;
    private const int LogoHeightPx = 40;
    private const double MaxColumnWidth = 60;
    private const int MaxSheetNameLength = 31;
    private const string FiltersSeparator = " · ";
    private const string FallbackSheetName = "Export";

    private const string TextFormat = "@";
    private const string IntegerFormat = "#,##0";
    private const string MoneyFormat = "#,##0.00";
    private const string DateFormat = "yyyy-mm-dd";
    private const string DateTimeFormat = "yyyy-mm-dd hh:mm";

    /// <summary>Characters that make Excel treat typed text as a formula (OWASP CSV injection list).</summary>
    private static readonly char[] FormulaStarts = ['=', '+', '-', '@', '\t', '\r'];

    private static readonly char[] InvalidSheetNameChars = [':', '\\', '/', '?', '*', '[', ']'];

    /// <summary>Builds the workbook bytes.</summary>
    /// <param name="table">The export.</param>
    /// <param name="context">Company, language and «صدّره … · التاريخ».</param>
    /// <param name="totalLabel">«الإجمالي» in the request's language.</param>
    public static byte[] Write(ExportTable table, PrintContext context, string totalLabel)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(SheetName(table.Title));
        sheet.RightToLeft = context.IsArabic;

        var lastColumn = table.Columns.Count;
        var firstDataRow = HeaderRow + 1;
        var lastDataRow = HeaderRow + table.Rows.Count;

        WriteTop(sheet, table, context, lastColumn);
        FormatColumns(sheet, table.Columns, firstDataRow, Math.Max(lastDataRow, firstDataRow));
        WriteHeader(sheet, table.Columns);
        WriteRows(sheet, table);
        var lastRow = WriteTotals(sheet, table.Columns, firstDataRow, lastDataRow, totalLabel);

        sheet.Range(HeaderRow, FirstColumn, Math.Max(lastDataRow, HeaderRow), lastColumn).SetAutoFilter();
        sheet.SheetView.FreezeRows(HeaderRow);
        foreach (var column in sheet.Columns(FirstColumn, lastColumn))
        {
            column.AdjustToContents(HeaderRow, lastRow);
            column.Width = Math.Min(column.Width, MaxColumnWidth);
        }

        AddLogo(sheet, context, lastColumn);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteTop(IXLWorksheet sheet, ExportTable table, PrintContext context, int lastColumn)
    {
        MergedLine(sheet, TitleRow, lastColumn, table.Title).Style.Font.SetBold().Font.SetFontSize(TitleFontSize);
        sheet.Row(TitleRow).Height = TitleRowHeight;
        MergedLine(sheet, InfoRow, lastColumn, $"{context.CompanyName}{FiltersSeparator}{context.PrintedByLine}");

        if (table.Filters.Count > 0)
            MergedLine(sheet, FiltersRow, lastColumn, string.Join(FiltersSeparator, table.Filters.Select(f => $"{f.Label}: {f.Value}")));
    }

    private static IXLCell MergedLine(IXLWorksheet sheet, int row, int lastColumn, string text)
    {
        var cell = sheet.Cell(row, FirstColumn);
        cell.Style.NumberFormat.Format = TextFormat;
        SetText(cell, text);
        if (lastColumn > FirstColumn)
            sheet.Range(row, FirstColumn, row, lastColumn).Merge();
        return cell;
    }

    /// <summary>Rule 10: every data column gets its format before values are written.</summary>
    private static void FormatColumns(IXLWorksheet sheet, IReadOnlyList<ExportColumn> columns, int firstRow, int lastRow)
    {
        for (var i = 0; i < columns.Count; i++)
        {
            sheet.Range(firstRow, i + 1, lastRow, i + 1).Style.NumberFormat.Format = columns[i].Kind switch
            {
                ExportColumnKind.Text => TextFormat,
                ExportColumnKind.Integer => IntegerFormat,
                ExportColumnKind.Money => MoneyFormat,
                ExportColumnKind.Date => DateFormat,
                ExportColumnKind.DateTime => DateTimeFormat,
                _ => throw new ArgumentOutOfRangeException(nameof(columns), columns[i].Kind, null)
            };
        }
    }

    private static void WriteHeader(IXLWorksheet sheet, IReadOnlyList<ExportColumn> columns)
    {
        for (var i = 0; i < columns.Count; i++)
        {
            var cell = sheet.Cell(HeaderRow, i + 1);
            cell.Style.NumberFormat.Format = TextFormat;
            SetText(cell, columns[i].Header);
        }

        var header = sheet.Range(HeaderRow, FirstColumn, HeaderRow, columns.Count).Style;
        header.Font.Bold = true;
        header.Fill.BackgroundColor = XLColor.LightGray;
        header.Border.BottomBorder = XLBorderStyleValues.Thin;
    }

    private static void WriteRows(IXLWorksheet sheet, ExportTable table)
    {
        for (var r = 0; r < table.Rows.Count; r++)
        {
            var row = table.Rows[r];
            for (var c = 0; c < table.Columns.Count; c++)
            {
                if (row[c] is not { } value)
                    continue;

                var column = table.Columns[c];
                var cell = sheet.Cell(HeaderRow + 1 + r, c + 1);
                switch (column.Kind)
                {
                    case ExportColumnKind.Text:
                        SetText(cell, ExportValues.AsText(value));
                        break;
                    case ExportColumnKind.Integer:
                    case ExportColumnKind.Money:
                        cell.Value = ExportValues.AsNumber(value, column);
                        break;
                    case ExportColumnKind.Date:
                        cell.Value = ExportValues.AsDate(value, column);
                        break;
                    case ExportColumnKind.DateTime:
                        cell.Value = CompanyClock.ToLocal(ExportValues.AsDateTime(value, column));
                        break;
                }
            }
        }
    }

    /// <summary>A sums row under the total columns; returns the last used row.</summary>
    private static int WriteTotals(IXLWorksheet sheet, IReadOnlyList<ExportColumn> columns, int firstDataRow, int lastDataRow, string totalLabel)
    {
        var totals = columns.Select((column, index) => (column, index))
            .Where(x => x.column.Total && ExportValues.IsNumeric(x.column.Kind))
            .ToList();
        if (totals.Count == 0 || lastDataRow < firstDataRow)
            return Math.Max(lastDataRow, HeaderRow);

        var totalsRow = lastDataRow + 1;
        var labelIndex = Enumerable.Range(0, columns.Count).FirstOrDefault(i => !totals.Any(t => t.index == i));
        if (!totals.Any(t => t.index == labelIndex))
        {
            var label = sheet.Cell(totalsRow, labelIndex + 1);
            label.Style.NumberFormat.Format = TextFormat;
            SetText(label, totalLabel);
        }

        foreach (var (column, index) in totals)
        {
            var letter = sheet.Column(index + 1).ColumnLetter();
            var cell = sheet.Cell(totalsRow, index + 1);
            cell.FormulaA1 = $"SUM({letter}{firstDataRow}:{letter}{lastDataRow})";
            cell.Style.NumberFormat.Format = column.Kind == ExportColumnKind.Integer ? IntegerFormat : MoneyFormat;
        }

        var style = sheet.Range(totalsRow, FirstColumn, totalsRow, columns.Count).Style;
        style.Font.Bold = true;
        style.Border.TopBorder = XLBorderStyleValues.Thin;
        return totalsRow;
    }

    /// <summary>Writes text; text Excel could read as a formula keeps a quote prefix so it stays text when edited.</summary>
    internal static void SetText(IXLCell cell, string text)
    {
        cell.Value = text;
        if (text.Length > 0 && Array.IndexOf(FormulaStarts, text[0]) >= 0)
            cell.Style.IncludeQuotePrefix = true;
    }

    private static void AddLogo(IXLWorksheet sheet, PrintContext context, int lastColumn)
    {
        if (context.Company.Logo is not { Length: > 0 } logo)
            return;

        using var stream = new MemoryStream(logo);
        var picture = sheet.AddPicture(stream);
        var width = picture.OriginalWidth * LogoHeightPx / Math.Max(picture.OriginalHeight, 1);
        picture.MoveTo(sheet.Cell(TitleRow, lastColumn + 1)).WithSize(width, LogoHeightPx);
    }

    internal static string SheetName(string title)
    {
        var clean = new string(title.Where(c => Array.IndexOf(InvalidSheetNameChars, c) < 0).ToArray()).Trim();
        if (clean.Length == 0)
            clean = FallbackSheetName;
        return clean.Length > MaxSheetNameLength ? clean[..MaxSheetNameLength] : clean;
    }
}
