using Application.DTOs.Printing;
using Domain.Enums;

namespace Application.Services.contract.Printing;

/// <summary>The print history (F12): «آخر طباعة» per document and the last paper size per user and form.</summary>
public interface IPrintLogService
{
    /// <summary>
    /// Records that the current user printed a document, and saves it at once. The user comes from
    /// the token; throws <see cref="InvalidOperationException"/> when the request is anonymous.
    /// </summary>
    /// <param name="template">The printed form.</param>
    /// <param name="documentType">The kind of document.</param>
    /// <param name="documentId">The document's id.</param>
    /// <param name="paperSize">The paper chosen.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    Task LogAsync(PrintTemplate template, DocumentType documentType, int documentId, PaperSize paperSize,
        CancellationToken cancellationToken = default);

    /// <summary>The latest print of each form of one document, newest first.</summary>
    /// <param name="documentType">The kind of document.</param>
    /// <param name="documentId">The document's id.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<IReadOnlyList<PrintLogItemDto>> GetLatestPerTemplateAsync(DocumentType documentType, int documentId,
        CancellationToken cancellationToken = default);

    /// <summary>The paper size the current user chose the last time they printed <paramref name="template"/>; null if never.</summary>
    /// <param name="template">The form.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<PaperSize?> GetLastPaperSizeAsync(PrintTemplate template, CancellationToken cancellationToken = default);
}
