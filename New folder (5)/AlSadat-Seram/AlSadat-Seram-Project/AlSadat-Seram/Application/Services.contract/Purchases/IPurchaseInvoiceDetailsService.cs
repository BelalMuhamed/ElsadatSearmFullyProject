using Application.DTOs.Purchases;
using Domain.Common;

namespace Application.Services.contract.Purchases;

/// <summary>One purchase invoice, and what a warehouse received of it (contract M6 §2.4, §2.5).</summary>
public interface IPurchaseInvoiceDetailsService
{
    /// <summary>The invoice for its page and its edit form. 404 <c>Purchase.NotFound</c>.</summary>
    Task<Result<PurchaseInvoiceDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// The receipt slip of one warehouse, without prices: for holders of <c>Purchases.Invoices.View</c> and that
    /// warehouse's keepers. 404 for anyone else, and when it received nothing.
    /// </summary>
    Task<Result<PurchaseReceiptSlipDto>> ReceiptAsync(int id, int warehouseId, CancellationToken cancellationToken = default);
}
