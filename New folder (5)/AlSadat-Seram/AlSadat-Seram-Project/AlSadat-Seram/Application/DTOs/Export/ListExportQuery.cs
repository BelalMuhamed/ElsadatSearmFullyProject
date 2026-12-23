namespace Application.DTOs.Export;

/// <summary>What every list export asks for besides its filters (D59): the file type, the columns, and the picked ids or one page.</summary>
public abstract class ListExportQuery
{
    public ExportFormat Format { get; set; } = ExportFormat.Excel;

    /// <summary>Column keys separated by commas; empty = all.</summary>
    public string? Columns { get; set; }

    /// <summary>Picked ids separated by commas.</summary>
    public string? Ids { get; set; }

    /// <summary>With <see cref="PageSize"/>: that page of the list only.</summary>
    public int? Page { get; set; }

    public int? PageSize { get; set; }
}
