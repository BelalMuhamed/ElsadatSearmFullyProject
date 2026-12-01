namespace Application.DTOs.Files;

/// <summary>A file the API sends back for download: an export, a printed PDF, or an attachment.</summary>
/// <param name="Content">The file bytes.</param>
/// <param name="FileName">The name the browser saves it as.</param>
/// <param name="ContentType">The MIME type, e.g. <c>application/pdf</c>.</param>
public sealed record FileDownload(byte[] Content, string FileName, string ContentType)
{
    /// <summary>MIME type of a PDF.</summary>
    public const string PdfContentType = "application/pdf";

    /// <summary>MIME type of an Excel workbook (.xlsx).</summary>
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}
