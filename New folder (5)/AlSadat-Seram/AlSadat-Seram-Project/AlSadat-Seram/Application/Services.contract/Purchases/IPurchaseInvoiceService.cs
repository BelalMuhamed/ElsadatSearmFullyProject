using Application.DTOs.Authorization;
using Application.DTOs.Files;
using Application.DTOs.Purchases;
using Domain.Common;

namespace Application.Services.contract.Purchases;

/// <summary>
/// Purchase invoices: the list and the draft, screens 22 and 23 (contract M6 §2.1, §2.2). A draft moves no
/// stock and no money.
/// </summary>
public interface IPurchaseInvoiceService
{
    /// <summary>One page of invoices, newest first, and the tiles above it. 400 <c>Common.InvalidDateRange</c>.</summary>
    Task<Result<PurchaseInvoiceListDto>> ListAsync(PurchaseInvoiceListQuery query, CancellationToken cancellationToken = default);

    /// <summary>The list as Excel or PDF (D59).</summary>
    Task<Result<FileDownload>> ExportAsync(PurchaseInvoiceExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a new draft → 201. 400 for wrong fields, <c>Purchase.NoLines</c> or <c>Purchase.TooManyLines</c>;
    /// 404 <c>Supplier.NotFound</c>, <c>Product.NotFound</c>; 409 <c>Supplier.Inactive</c>, <c>Product.Inactive</c>.
    /// </summary>
    Task<Result<CreatedIdDto>> CreateAsync(SavePurchaseInvoiceRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces a draft, its lines as a whole. As <see cref="CreateAsync"/>, plus 404 <c>Purchase.NotFound</c> and
    /// 409 <c>Purchase.NotDraft</c>. The draft's own supplier is accepted even if it was deactivated since.
    /// </summary>
    Task<Result<CreatedIdDto>> UpdateAsync(int id, UpdatePurchaseInvoiceRequest request, CancellationToken cancellationToken = default);

    /// <summary>Really deletes a draft; 409 <c>Purchase.NotDraft</c> for anything else.</summary>
    Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The latest invoice, not cancelled, of this supplier with this number (D168); null data when none.</summary>
    /// <param name="supplierId">The supplier.</param>
    /// <param name="number">The number on their paper.</param>
    /// <param name="exceptId">The draft being edited.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<SupplierNumberUseDto?>> SupplierNumberAsync(int supplierId, string? number, int? exceptId, CancellationToken cancellationToken = default);

    /// <summary>What each product last cost in a confirmed invoice from any supplier; free lines don't count, and a product never bought is left out.</summary>
    /// <param name="productIds">Ids separated by commas, at most 500.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<Result<IReadOnlyList<LastPurchasePriceDto>>> LastPricesAsync(string? productIds, CancellationToken cancellationToken = default);

    /// <summary>The empty lines sheet.</summary>
    Task<Result<FileDownload>> LinesTemplateAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads a lines file for the form; saves nothing (contract M6 §2.6). 400 <c>Purchase.TooManyLines</c> over 500 rows.</summary>
    Task<Result<PurchaseLinesImportDto>> ReadLinesAsync(AttachmentUpload file, CancellationToken cancellationToken = default);
}
