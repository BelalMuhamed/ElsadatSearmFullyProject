namespace Application.DTOs.Export;

/// <summary>The file type of an export (the «تصدير Excel / PDF» button).</summary>
public enum ExportFormat : byte
{
    /// <summary>An .xlsx workbook with real numbers and dates.</summary>
    Excel = 1,

    /// <summary>A PDF table on the shared print base.</summary>
    Pdf = 2
}

/// <summary>How a column's values are written: decides the cell type and number format.</summary>
public enum ExportColumnKind : byte
{
    /// <summary>Text (names, codes, phones); the Excel column is formatted as text before writing.</summary>
    Text = 1,

    /// <summary>A whole number: <c>1,164</c>.</summary>
    Integer = 2,

    /// <summary>A money amount with two decimals: <c>121,859.00</c>.</summary>
    Money = 3,

    /// <summary>A date: <c>2026-10-18</c>.</summary>
    Date = 4,

    /// <summary>A date and time (company local time): <c>2026-10-18 11:05</c>.</summary>
    DateTime = 5,

    /// <summary>A stock quantity (D124): <c>1,164</c>, with up to three decimals only when it has them (<c>12.5</c>).</summary>
    Quantity = 6
}

/// <summary>One column of an export.</summary>
/// <param name="Header">The header text, already in the request's language.</param>
/// <param name="Kind">How the values are written.</param>
/// <param name="Total">True to add a sum under the column (numeric kinds only).</param>
public sealed record ExportColumn(string Header, ExportColumnKind Kind, bool Total = false);

/// <summary>One filter shown above the table, e.g. «الفترة: أكتوبر ٢٠٢٦».</summary>
/// <param name="Label">The filter's name, already localized.</param>
/// <param name="Value">The chosen value, already localized.</param>
public sealed record ExportFilter(string Label, string Value);

/// <summary>
/// What a module exports (F10): the screen's title, its columns, the rows that match the screen's
/// filters, and those filters. Every row has one value per column, of the column's kind
/// (<see cref="string"/>; <see cref="int"/>/<see cref="long"/>/<see cref="decimal"/>; <see cref="System.DateTime"/>/<see cref="DateOnly"/>), or null.
/// </summary>
/// <param name="Title">The screen's title, e.g. «فواتير البيع».</param>
/// <param name="FileNamePrefix">ASCII file name start, e.g. <c>sales-invoices</c>; the date and extension are added.</param>
/// <param name="Columns">The columns, in screen order.</param>
/// <param name="Rows">The rows, at most <see cref="ExportLimits.MaxRows"/>.</param>
/// <param name="Filters">The filters in effect; empty when none.</param>
public sealed record ExportTable(
    string Title,
    string FileNamePrefix,
    IReadOnlyList<ExportColumn> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    IReadOnlyList<ExportFilter> Filters);

/// <summary>Limits of a direct (non-background) export (D45).</summary>
public static class ExportLimits
{
    /// <summary>
    /// The most rows one export returns. A module counts first and refuses with
    /// <c>Export.TooManyRows</c> above it; background export for more comes with F14.
    /// </summary>
    public const int MaxRows = 5000;
}
