using Application.DTOs.Purchases;
using Domain.Common;

namespace Application.Services.contract.Purchases;

/// <summary>Confirming a purchase invoice, screen 24 (contract M6 §1.5, §2.3): stock, entry and number in one transaction.</summary>
public interface IPurchaseConfirmationService
{
    /// <summary>
    /// What confirming with this split would do; writes nothing. 404 <c>Purchase.NotFound</c>, <c>Warehouse.NotFound</c>;
    /// 409 <c>Purchase.NotDraft</c>, <c>Common.ConcurrencyConflict</c> (a line of an older version); 400 <c>Purchase.OverAllocated</c>.
    /// </summary>
    Task<Result<PurchaseConfirmPreviewDto>> PreviewAsync(int id, PurchaseReceiptsRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms it. As <see cref="PreviewAsync"/>, plus 409 <c>Purchase.NotFullyReceived</c>, <c>Supplier.Inactive</c>,
    /// <c>Product.Inactive</c>, <c>Warehouse.Inactive</c>, <c>Warehouse.Counting</c>; 400 <c>Purchase.ZeroTotal</c>.
    /// </summary>
    Task<Result<ConfirmedPurchaseInvoiceDto>> ConfirmAsync(int id, ConfirmPurchaseInvoiceRequest request, CancellationToken cancellationToken = default);
}
