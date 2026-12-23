using Application.DTOs.Files;
using Domain.Common;

namespace Application.Services.contract.Purchases;

/// <summary>
/// The printed purchase papers, A4 (contract M6 §2.8). Each reads its document through the service of its page, so
/// it refuses whoever that page refuses.
/// </summary>
public interface IPurchasePrintService
{
    /// <summary>The invoice with its prices; a draft is marked «مسودة» and a cancelled one «ملغاة». 404 <c>Purchase.NotFound</c>.</summary>
    Task<Result<FileDownload>> InvoiceAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>What one warehouse received, without prices. As <see cref="IPurchaseInvoiceDetailsService.ReceiptAsync"/>.</summary>
    Task<Result<FileDownload>> ReceiptAsync(int id, int warehouseId, CancellationToken cancellationToken = default);

    /// <summary>The return with its prices, marked like the invoice. 404 <c>PurchaseReturn.NotFound</c>.</summary>
    Task<Result<FileDownload>> ReturnAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>What leaves one warehouse in a return, without prices. As <see cref="IPurchaseReturnReadService.SlipAsync"/>.</summary>
    Task<Result<FileDownload>> ReturnSlipAsync(int id, int warehouseId, CancellationToken cancellationToken = default);
}
