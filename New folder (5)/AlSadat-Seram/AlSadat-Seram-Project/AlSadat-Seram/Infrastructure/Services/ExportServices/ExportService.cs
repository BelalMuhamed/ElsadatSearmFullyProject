using System.Globalization;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.Services.contract.Export;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Printing;
using QuestPDF.Fluent;

namespace Infrastructure.Services.ExportServices;

/// <inheritdoc />
public sealed class ExportService(
    IPrintContextFactory contextFactory,
    ILocalizationService localization,
    TimeProvider timeProvider) : IExportService
{
    /// <summary>Returned when the rows exceed <see cref="ExportLimits.MaxRows"/> (D45).</summary>
    public const string TooManyRowsKey = "Export.TooManyRows";

    private const string TotalKey = "Export.Total";
    private const string FileStampFormat = "yyyyMMdd-HHmm";
    private const string ExcelExtension = ".xlsx";
    private const string PdfExtension = ".pdf";

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(ExportTable table, ExportFormat format, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (table.Columns.Count == 0)
            throw new ArgumentException("An export needs at least one column.", nameof(table));
        if (table.Rows.Any(row => row.Count != table.Columns.Count))
            throw new ArgumentException("Every export row needs one value per column.", nameof(table));

        if (table.Rows.Count > ExportLimits.MaxRows)
            return Result<FileDownload>.FailureKey(TooManyRowsKey);

        var context = await contextFactory.CreateAsync(table.Title, documentNumber: null, PaperSize.A4,
            PrintContextFactory.ExportedByKey, cancellationToken);
        var totalLabel = localization.Resolve(TotalKey);
        var stamp = CompanyClock.Now(timeProvider).ToString(FileStampFormat, CultureInfo.InvariantCulture);

        var file = format switch
        {
            ExportFormat.Excel => new FileDownload(ExcelExportWriter.Write(table, context, totalLabel),
                $"{table.FileNamePrefix}-{stamp}{ExcelExtension}", FileDownload.ExcelContentType),
            ExportFormat.Pdf => new FileDownload(new ExportPdfDocument(context, table, totalLabel).GeneratePdf(),
                $"{table.FileNamePrefix}-{stamp}{PdfExtension}", FileDownload.PdfContentType),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
        };

        return Result<FileDownload>.Success(file);
    }
}
