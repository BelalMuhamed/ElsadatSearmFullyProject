using Application.DTOs.Files;
using Application.DTOs.Import;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>A stock count's files (contract M4 §2.7): the blind sheet, the export and the Excel import of what was counted.</summary>
public interface IStockCountFileService
{
    /// <summary>The A4 sheet to count on, without the book quantities.</summary>
    Task<Result<FileDownload>> SheetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The count, or the differences report; the value column leaves the file without <c>Inventory.Stock.ViewCost</c>.</summary>
    Task<Result<FileDownload>> ExportAsync(int id, StockCountExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>The empty import sheet (code, counted, note). 409 <c>StockCount.NotInProgress</c>, like the calls below.</summary>
    Task<Result<FileDownload>> TemplateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Checks the file; a row that changes a counted line says from what to what. Nothing is saved (D61).</summary>
    Task<Result<ImportPreviewDto>> PreviewAsync(int id, AttachmentUpload file, CancellationToken cancellationToken = default);

    /// <summary>Writes the valid rows in one transaction; the rest come back as skipped (D62).</summary>
    Task<Result<ImportResultDto>> ImportAsync(int id, AttachmentUpload file, CancellationToken cancellationToken = default);

    /// <summary>The file's wrong rows with their reasons.</summary>
    Task<Result<FileDownload>> ErrorsFileAsync(int id, AttachmentUpload file, CancellationToken cancellationToken = default);
}
