using Application.DTOs.Import;
using ClosedXML.Excel;
using Infrastructure.Services.ExportServices;

namespace Infrastructure.Services.ImportServices;

/// <summary>One bad row of the errors file.</summary>
/// <param name="Values">The cell texts, in the template's column order.</param>
/// <param name="BadColumns">The indexes (0-based) of the cells with an error, coloured.</param>
/// <param name="Errors">Every reason, one per line.</param>
internal sealed record ImportErrorLine(IReadOnlyList<string?> Values, IReadOnlySet<int> BadColumns, string Errors);

/// <summary>
/// Writes the import template and the errors file with ClosedXML (FE-S4): the headers on row 1
/// (bold, frozen), right-to-left in Arabic, and every column formatted as text before anything is
/// written (rule 10) so phones and codes keep their leading zeros. Text that Excel could read as a
/// formula keeps a quote prefix.
/// </summary>
internal static class ExcelImportWriter
{
    private const int HeaderRow = 1;
    private const string TextFormat = "@";
    private const double MinColumnWidth = 14;
    private const double ErrorsColumnWidth = 60;
    private static readonly XLColor BadCellFill = XLColor.FromHtml("#FDE2E1");
    private static readonly XLColor ErrorsFont = XLColor.FromHtml("#B42318");

    /// <summary>An empty sheet with the headers only.</summary>
    /// <param name="sheetName">The module's title.</param>
    /// <param name="headers">The headers, required ones already marked.</param>
    /// <param name="options">For each header, the words its cells choose from, or null.</param>
    /// <param name="rightToLeft">True in Arabic.</param>
    public static byte[] Template(string sheetName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>?> options, bool rightToLeft)
    {
        using var workbook = new XLWorkbook();
        var sheet = NewSheet(workbook, sheetName, headers, rightToLeft);
        for (var c = 0; c < options.Count; c++)
        {
            if (options[c] is { } words)
                sheet.Range(HeaderRow + 1, c + 1, HeaderRow + ImportLimits.MaxRows, c + 1)
                    .CreateDataValidation().List($"\"{string.Join(',', words)}\"", inCellDropdown: true);
        }
        return Save(workbook, sheet, headers.Count, wideLastColumn: false);
    }

    /// <summary>The bad rows under the headers, with an extra errors column.</summary>
    /// <param name="sheetName">The module's title.</param>
    /// <param name="headers">The headers, required ones already marked.</param>
    /// <param name="errorsHeader">«الأخطاء» in the request's language.</param>
    /// <param name="lines">The bad rows.</param>
    /// <param name="rightToLeft">True in Arabic.</param>
    public static byte[] Errors(string sheetName, IReadOnlyList<string> headers, string errorsHeader, IReadOnlyList<ImportErrorLine> lines, bool rightToLeft)
    {
        using var workbook = new XLWorkbook();
        var sheet = NewSheet(workbook, sheetName, [.. headers, errorsHeader], rightToLeft);
        var errorsColumn = headers.Count + 1;

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var row = HeaderRow + 1 + i;
            for (var c = 0; c < line.Values.Count; c++)
            {
                var cell = sheet.Cell(row, c + 1);
                if (line.Values[c] is { } text)
                    ExcelExportWriter.SetText(cell, text);
                if (line.BadColumns.Contains(c))
                    cell.Style.Fill.BackgroundColor = BadCellFill;
            }

            var errors = sheet.Cell(row, errorsColumn);
            ExcelExportWriter.SetText(errors, line.Errors);
            errors.Style.Alignment.WrapText = true;
            errors.Style.Font.FontColor = ErrorsFont;
        }

        return Save(workbook, sheet, errorsColumn, wideLastColumn: true);
    }

    private static IXLWorksheet NewSheet(XLWorkbook workbook, string sheetName, IReadOnlyList<string> headers, bool rightToLeft)
    {
        var sheet = workbook.Worksheets.Add(ExcelExportWriter.SheetName(sheetName));
        sheet.RightToLeft = rightToLeft;
        for (var c = 1; c <= headers.Count; c++)
        {
            sheet.Column(c).Style.NumberFormat.Format = TextFormat;
            ExcelExportWriter.SetText(sheet.Cell(HeaderRow, c), headers[c - 1]);
        }

        var header = sheet.Range(HeaderRow, 1, HeaderRow, headers.Count).Style;
        header.Font.Bold = true;
        header.Fill.BackgroundColor = XLColor.LightGray;
        header.Border.BottomBorder = XLBorderStyleValues.Thin;
        sheet.SheetView.FreezeRows(HeaderRow);
        return sheet;
    }

    /// <param name="wideLastColumn">True for the errors column, whose reasons wrap.</param>
    private static byte[] Save(XLWorkbook workbook, IXLWorksheet sheet, int lastColumn, bool wideLastColumn)
    {
        foreach (var column in sheet.Columns(1, lastColumn))
        {
            column.AdjustToContents();
            column.Width = Math.Max(column.Width, MinColumnWidth);
        }

        if (wideLastColumn)
            sheet.Column(lastColumn).Width = ErrorsColumnWidth;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
