using System.Globalization;
using Application.Common.Import;
using Application.DTOs.Import;
using Application.Services.contract.Import;
using ClosedXML.Excel;

namespace Infrastructure.Services.ImportServices;

/// <summary>What <see cref="ExcelImportReader"/> found: the rows, or why the file can't be read.</summary>
/// <param name="ErrorKey">Null when the file was read.</param>
/// <param name="MissingFields">With <see cref="ImportErrorCodes.MissingColumns"/>: the required columns not found.</param>
/// <param name="Rows">The non-empty data rows.</param>
internal sealed record ImportSheet(string? ErrorKey, IReadOnlyList<ImportField> MissingFields, IReadOnlyList<ImportRowContext> Rows)
{
    public static ImportSheet Fail(string errorKey) => new(errorKey, [], []);
}

/// <summary>
/// Reads the first sheet of an .xlsx with ClosedXML (FE-S4). The header row is the one among the
/// first rows that matches the most columns, so a file with a title above the table (like an
/// export) still reads. A header matches by its Arabic or English text, ignoring case, extra spaces
/// and the «*» of required columns; unknown columns are ignored. Every cell comes back as trimmed
/// text: numbers without grouping, dates as <c>yyyy-MM-dd</c>, formulas by their last value.
/// </summary>
internal static class ExcelImportReader
{
    /// <summary>How many top rows may hold the header.</summary>
    private const int HeaderSearchRows = 10;

    private const char RequiredMark = '*';
    private const string DateFormat = "yyyy-MM-dd";
    private const string DateTimeFormat = "yyyy-MM-dd HH:mm";

    /// <summary>Above this a whole number is written as a double, not a long.</summary>
    private const double LargestExactWhole = 1e15;

    /// <summary>An .xlsx is a zip: it starts with «PK\x03\x04».</summary>
    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

    /// <summary>Reads the rows.</summary>
    /// <param name="content">The file bytes.</param>
    /// <param name="fields">The module's columns.</param>
    /// <param name="headerTexts">Every accepted header text by column key.</param>
    public static ImportSheet Read(byte[] content, IReadOnlyList<ImportField> fields, IReadOnlyDictionary<string, IReadOnlyList<string>> headerTexts)
    {
        if (!content.AsSpan().StartsWith(ZipSignature))
            return ImportSheet.Fail(ImportErrorCodes.NotExcel);

        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(new MemoryStream(content, writable: false));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // A zip that is not a workbook (a .docx, a damaged file): the user's file, not our bug.
            return ImportSheet.Fail(ImportErrorCodes.NotExcel);
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.FirstOrDefault();
            var lastRow = sheet?.LastRowUsed()?.RowNumber() ?? 0;
            var lastColumn = sheet?.LastColumnUsed()?.ColumnNumber() ?? 0;
            if (sheet is null || lastRow == 0)
                return ImportSheet.Fail(ImportErrorCodes.NoRows);

            var lookup = HeaderLookup(fields, headerTexts);
            var (headerRow, columns) = FindHeader(sheet, lastRow, lastColumn, lookup);

            var missing = fields.Where(f => f.Required && !columns.ContainsKey(f.Key)).ToList();
            if (columns.Count == 0 && missing.Count == 0)
                missing = [.. fields];
            if (missing.Count > 0)
                return new ImportSheet(ImportErrorCodes.MissingColumns, missing, []);

            var rows = new List<ImportRowContext>();
            for (var r = headerRow + 1; r <= lastRow; r++)
            {
                var values = new Dictionary<string, string?>(fields.Count);
                foreach (var field in fields)
                    values[field.Key] = columns.TryGetValue(field.Key, out var c) ? CellText(sheet.Cell(r, c)) : null;
                if (values.Values.All(v => v is null))
                    continue;
                if (rows.Count == ImportLimits.MaxRows)
                    return ImportSheet.Fail(ImportErrorCodes.TooManyRows);

                rows.Add(new ImportRowContext(r, values));
            }

            return rows.Count == 0 ? ImportSheet.Fail(ImportErrorCodes.NoRows) : new ImportSheet(null, [], rows);
        }
    }

    /// <summary>The header form compared: trimmed, without «*», single spaces, lower case.</summary>
    internal static string NormalizeHeader(string text)
        => string.Join(' ', text.Trim().TrimEnd(RequiredMark).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToLowerInvariant();

    private static Dictionary<string, string> HeaderLookup(IReadOnlyList<ImportField> fields, IReadOnlyDictionary<string, IReadOnlyList<string>> headerTexts)
    {
        var lookup = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in fields)
            foreach (var text in headerTexts[field.Key])
                lookup.TryAdd(NormalizeHeader(text), field.Key);
        return lookup;
    }

    /// <summary>The top row matching the most columns, and the column number of each field found in it.</summary>
    private static (int Row, Dictionary<string, int> Columns) FindHeader(IXLWorksheet sheet, int lastRow, int lastColumn, Dictionary<string, string> lookup)
    {
        var best = (Row: 0, Columns: new Dictionary<string, int>());
        for (var r = 1; r <= Math.Min(HeaderSearchRows, lastRow); r++)
        {
            var columns = new Dictionary<string, int>();
            for (var c = 1; c <= lastColumn; c++)
            {
                if (CellText(sheet.Cell(r, c)) is { } text && lookup.TryGetValue(NormalizeHeader(text), out var key))
                    columns.TryAdd(key, c);
            }

            if (columns.Count > best.Columns.Count)
                best = (r, columns);
        }

        return best;
    }

    private static string? CellText(IXLCell cell)
    {
        var value = cell.HasFormula ? FormulaValue(cell) : cell.Value;
        var text = value.Type switch
        {
            XLDataType.Blank => null,
            XLDataType.Text => value.GetText(),
            XLDataType.Number => NumberText(value.GetNumber()),
            XLDataType.DateTime => DateText(value.GetDateTime()),
            XLDataType.Boolean => value.GetBoolean().ToString(CultureInfo.InvariantCulture),
            XLDataType.TimeSpan => value.GetTimeSpan().ToString("c", CultureInfo.InvariantCulture),
            _ => value.ToString(CultureInfo.InvariantCulture)
        };
        text = text?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>
    /// The value Excel saved with the formula; a file saved by a tool that kept no value is
    /// calculated here, and a formula ClosedXML can't calculate reads as empty.
    /// </summary>
    private static XLCellValue FormulaValue(IXLCell cell)
    {
        if (!cell.CachedValue.IsBlank)
            return cell.CachedValue;
        try
        {
            return cell.Value;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return Blank.Value;
        }
    }

    private static string NumberText(double number)
        => double.IsInteger(number) && Math.Abs(number) < LargestExactWhole
            ? ((long)number).ToString(CultureInfo.InvariantCulture)
            : number.ToString(CultureInfo.InvariantCulture);

    private static string DateText(DateTime date)
        => date.TimeOfDay == TimeSpan.Zero
            ? date.ToString(DateFormat, CultureInfo.InvariantCulture)
            : date.ToString(DateTimeFormat, CultureInfo.InvariantCulture);
}
