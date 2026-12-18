using Application.DTOs.Files;
using Application.DTOs.Import;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>
/// A warehouse's opening stock by Excel import (contract M4 §1.10, D125): product code, quantity and
/// unit cost per row. Confirming writes <c>OpeningBalance</c> movements and one entry Dr Inventory /
/// Cr Opening balances, linked to the warehouse (D132). Every call answers 404 <c>Warehouse.NotFound</c>,
/// and 409 <c>Warehouse.Inactive</c> / <c>Warehouse.Counting</c> when the warehouse can't take stock.
/// </summary>
public interface IOpeningStockService
{
    /// <summary>The empty sheet.</summary>
    /// <param name="warehouseId">The warehouse.</param>
    /// <param name="cancellationToken">Cancels the database read.</param>
    Task<Result<FileDownload>> TemplateAsync(int warehouseId, CancellationToken cancellationToken = default);

    /// <summary>Checks the file; nothing is saved (D61).</summary>
    /// <param name="warehouseId">The warehouse.</param>
    /// <param name="file">The uploaded file.</param>
    /// <param name="cancellationToken">Cancels reading and the checks.</param>
    Task<Result<ImportPreviewDto>> PreviewAsync(int warehouseId, AttachmentUpload file, CancellationToken cancellationToken = default);

    /// <summary>Adds the valid rows and the entry in one transaction; the rest come back as skipped (D62).</summary>
    /// <param name="warehouseId">The warehouse.</param>
    /// <param name="file">The same file as the review.</param>
    /// <param name="cancellationToken">Cancels reading, checks and the save.</param>
    Task<Result<OpeningStockImportResultDto>> ImportAsync(int warehouseId, AttachmentUpload file, CancellationToken cancellationToken = default);

    /// <summary>The file's wrong rows with their reasons.</summary>
    /// <param name="warehouseId">The warehouse.</param>
    /// <param name="file">The same file as the review.</param>
    /// <param name="cancellationToken">Cancels reading and the checks.</param>
    Task<Result<FileDownload>> ErrorsFileAsync(int warehouseId, AttachmentUpload file, CancellationToken cancellationToken = default);
}
