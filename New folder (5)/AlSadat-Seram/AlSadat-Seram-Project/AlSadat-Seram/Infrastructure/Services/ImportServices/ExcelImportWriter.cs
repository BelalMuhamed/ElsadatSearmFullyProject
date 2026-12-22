using Application.DTOs.Import;
using Application.Services.contract.Import;
using ClosedXML.Excel;
using Infrastructure.Services.ExportServices;

namespace Infrastructure.Services.ImportServices;

/// <summary>One bad row of the errors file.</summary>
/// <param name="Values">The cell texts, in the template's column order.</param>
/// <param name="BadColumns">The indexes (0-based) of the cells with an error, coloured.</param>
/// <param name="Errors">Every reason, one per line.</param>
internal sealed record ImportErrorLine(IReadOnlyList<string?> Values, IReadOnlySet<int> BadColumns, string Errors);

/// <summary>What the cells of each column choose from in Excel.</summary>
/// <param name="Words">For each column, its few fixed words, or null.</param>
/// <param name="Keys">The columns' keys, in the same order.</param>
/// <param name="Lists">The longer lists read from the database.</param>
/// <param name="NotInList">What Excel says about a name outside its list.</param>
internal sealed record ImportChoices(
    IReadOnlyList<IReadOnlyList<string>?> Words, IReadOnlyList<string> Keys, IReadOnlyList<ImportList> Lists, string NotInList);

/// <summary>
/// Writes the import template and the errors file with ClosedXML (FE-S4): the headers on row 1
/// (bold, frozen), right-to-left in Arabic, and every column formatted as text before anything is
/// written (rule 10) so phones and codes keep their leading zeros. Text that Excel could read as a
/// formula keeps a quote prefix.
/// </summary>
internal static class ExcelImportWriter
{
    private const int HeaderRow = 1;
    /// <summary>The hidden sheet behind the long lists: Excel takes at most 255 letters inside the rule itself.</summary>
    private const string ListsSheet = "Lists";

    private const string TextFormat = "@";
    private const double MinColumnWidth = 14;
    private const double ErrorsColumnWidth = 60;
    private static readonly XLColor BadCellFill = XLColor.FromHtml("#FDE2E1");
    private static readonly XLColor ErrorsFont = XLColor.FromHtml("#B42318");

    /// <summary>An empty sheet with the headers only.</summary>
    /// <param name="sheetName">The module's title.</param>
    /// <param name="headers">The headers, required ones already marked.</param>
    /// <param name="choices">What the cells choose from.</param>
    /// <param name="rightToLeft">True in Arabic.</param>
    public static byte[] Template(string sheetName, IReadOnlyList<string> headers, ImportChoices choices, bool rightToLeft)
    {
        using var workbook = new XLWorkbook();
        var sheet = NewSheet(workbook, sheetName, headers, rightToLeft);
        AddChoices(workbook, sheet, choices);
        return Save(workbook, sheet, headers.Count, wideLastColumn: false);
    }

    /// <summary>The bad rows under the headers, with an extra errors column.</summary>
    /// <param name="sheetName">The module's title.</param>
    /// <param name="headers">The headers, required ones already marked.</param>
    /// <param name="errorsHeader">«الأخطاء» in the request's language.</param>
    /// <param name="lines">The bad rows.</param>
    /// <param name="choices">What the cells choose from while they are corrected.</param>
    /// <param name="rightToLeft">True in Arabic.</param>
    public static byte[] Errors(string sheetName, IReadOnlyList<string> headers, string errorsHeader, IReadOnlyList<ImportErrorLine> lines, ImportChoices choices, bool rightToLeft)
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

        AddChoices(workbook, sheet, choices);
        return Save(workbook, sheet, errorsColumn, wideLastColumn: true);
    }

    private static void AddChoices(XLWorkbook workbook, IXLWorksheet sheet, ImportChoices choices)
    {
        for (var c = 0; c < choices.Words.Count; c++)
        {
            if (choices.Words[c] is { } words)
                Cells(sheet, c + 1).CreateDataValidation().List($"\"{string.Join(',', words)}\"", inCellDropdown: true);
        }

        var lists = choices.Lists.Where(l => l.Items.Count > 0).ToList();
        if (lists.Count == 0)
            return;

        // Always after the data sheet: the reader takes the first one.
        var source = workbook.Worksheets.Add(ListsSheet);
        var keys = choices.Keys.ToList();
        var next = 1;
        foreach (var list in lists)
        {
            var (groups, names) = (next, next + 1);
            next += 2;
            for (var i = 0; i < list.Items.Count; i++)
            {
                if (list.Items[i].Group is { } group)
                    ExcelExportWriter.SetText(source.Cell(i + 1, groups), group);
                ExcelExportWriter.SetText(source.Cell(i + 1, names), list.Items[i].Name);
            }

            var column = keys.IndexOf(list.Column) + 1;
            var all = Area(names, list.Items.Count);
            var rule = Cells(sheet, column).CreateDataValidation();
            rule.List(list.GroupColumn is { } groupColumn
                ? OfGroup($"TRIM(${sheet.Column(keys.IndexOf(groupColumn) + 1).ColumnLetter()}{HeaderRow + 1})", Area(groups, list.Items.Count), names, all)
                : all, inCellDropdown: true);
            // A warning, not a stop: the file may be older than a name added since, and the server checks anyway.
            rule.ErrorStyle = XLErrorStyle.Warning;
            rule.ErrorMessage = choices.NotInList;
        }
        source.Hide();

        string Area(int column, int count)
        {
            var letter = source.Column(column).ColumnLetter();
            return $"{ListsSheet}!${letter}$1:${letter}${count}";
        }

        // Every name while the group's cell is empty, else the rows of that group, which follow each other.
        string OfGroup(string group, string groups, int names, string all)
            => $"IF({group}=\"\",{all},OFFSET({ListsSheet}!${source.Column(names).ColumnLetter()}$1,MATCH({group},{groups},0)-1,0,COUNTIF({groups},{group}),1))";
    }

    /// <summary>A column's cells under the header, down to the most rows a file may have.</summary>
    private static IXLRange Cells(IXLWorksheet sheet, int column)
        => sheet.Range(HeaderRow + 1, column, HeaderRow + ImportLimits.MaxRows, column);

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
