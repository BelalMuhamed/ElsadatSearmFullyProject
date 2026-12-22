using Application.DTOs.Files;
using Application.DTOs.Parties;
using Domain.Common;

namespace Application.Services.contract.Parties;

/// <summary>
/// The balances customers and suppliers start with, by Excel import (contract M5 §1.8, D154): phone, amount
/// and side, and points for customers. Confirming posts one entry dated today against «أرصدة افتتاحية» and
/// the points. A row is refused when its party is unknown, already has entries, or already has points.
/// </summary>
public interface IOpeningBalanceService
{
    /// <summary>The empty sheet.</summary>
    Task<Result<FileDownload>> TemplateAsync(OpeningBalanceParty party, CancellationToken cancellationToken = default);

    /// <summary>Checks the file and adds up its valid rows; nothing is saved (D61).</summary>
    Task<Result<OpeningBalancePreviewDto>> PreviewAsync(OpeningBalanceParty party, AttachmentUpload file, CancellationToken cancellationToken = default);

    /// <summary>
    /// Posts the valid rows in one transaction; the rest come back as skipped (D62). Two people confirming the
    /// same file at once: the second waits, then finds every row taken.
    /// </summary>
    Task<Result<OpeningBalanceImportResultDto>> ImportAsync(OpeningBalanceParty party, AttachmentUpload file, CancellationToken cancellationToken = default);

    /// <summary>The file's wrong rows with their reasons.</summary>
    Task<Result<FileDownload>> ErrorsFileAsync(OpeningBalanceParty party, AttachmentUpload file, CancellationToken cancellationToken = default);
}
