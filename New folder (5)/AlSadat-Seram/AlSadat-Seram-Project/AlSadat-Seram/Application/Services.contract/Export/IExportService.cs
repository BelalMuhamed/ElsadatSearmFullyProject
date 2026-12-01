using Application.DTOs.Export;
using Application.DTOs.Files;
using Domain.Common;

namespace Application.Services.contract.Export;

/// <summary>
/// Turns a screen's table into a file (F10, D7, D45): an RTL .xlsx with real numbers and dates, or
/// a PDF table with the company header. Both carry the title, the filters, and who exported it when.
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Builds the file for the current user. More than <see cref="ExportLimits.MaxRows"/> rows returns
    /// 400 <c>Export.TooManyRows</c>; a row whose length differs from the columns is a bug and throws
    /// <see cref="ArgumentException"/>.
    /// </summary>
    /// <param name="table">The title, columns, rows and filters.</param>
    /// <param name="format">Excel or PDF.</param>
    /// <param name="cancellationToken">Cancels reading the company and user data.</param>
    Task<Result<FileDownload>> ExportAsync(ExportTable table, ExportFormat format, CancellationToken cancellationToken = default);
}
