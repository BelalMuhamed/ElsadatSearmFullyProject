using Application.DTOs.FinanceDtos;

namespace Application.DTOs.Purchases;

/// <summary>
/// An invoice with everything its page and its edit form show (contract M6 §2.4). Every amount and discount is null for a
/// reader who may not see prices (D174).
/// </summary>
/// <param name="Number">Null while it is a draft (D164).</param>
/// <param name="Date">As in the list.</param>
/// <param name="Status"><c>Draft</c>, <c>Confirmed</c> or <c>Cancelled</c>.</param>
/// <param name="CancelPending">The waiting cancellation request, or null.</param>
/// <param name="Entries">Its journal entries, oldest first: the confirmation's, and a cancellation's.</param>
/// <param name="Returns">Its returns, newest first; empty without <c>Purchases.Returns.View</c>.</param>
/// <param name="Actions">What the reader can do now.</param>
public sealed record PurchaseInvoiceDetailsDto(
    int Id,
    string? Number,
    PurchaseSupplierDto Supplier,
    string? SupplierInvoiceNumber,
    DateOnly? SupplierInvoiceDate,
    DateOnly Date,
    string Status,
    string? DiscountType,
    decimal? DiscountValue,
    decimal VatRate,
    decimal? LinesTotal,
    decimal? DiscountAmount,
    decimal? NetAmount,
    decimal? VatAmount,
    decimal? TotalAmount,
    string? Note,
    string? CancelReason,
    PurchaseCancelPendingDto? CancelPending,
    IReadOnlyList<PurchaseInvoiceLineDto> Lines,
    IReadOnlyList<PurchaseEntryRefDto> Entries,
    IReadOnlyList<PurchaseInvoiceReturnDto> Returns,
    IReadOnlyList<PurchaseTimelineItemDto> Timeline,
    PurchaseInvoiceActionsDto Actions,
    string RowVersion);

/// <summary>The invoice's supplier.</summary>
public sealed record PurchaseSupplierDto(int Id, string Name, string Phone, bool IsActive);

/// <summary>A cancellation request that waits.</summary>
public sealed record PurchaseCancelPendingDto(int RequestId, string Reason, string? RequestedBy, DateTime RequestedAt);

/// <summary>One line; <paramref name="Receipts"/> is empty for a draft, and the amounts are null without prices (D174).</summary>
/// <param name="UnitCost">What each unit costs the stock.</param>
public sealed record PurchaseInvoiceLineDto(
    int Id,
    int ProductId,
    string ProductCode,
    string ProductName,
    bool ProductIsActive,
    decimal Quantity,
    decimal? UnitPrice,
    string? DiscountType,
    decimal? DiscountValue,
    decimal? DiscountAmount,
    decimal? LineTotal,
    decimal? NetAmount,
    decimal? UnitCost,
    IReadOnlyList<PurchaseLineReceiptDto> Receipts);

/// <summary>How much of the line a warehouse received.</summary>
public sealed record PurchaseLineReceiptDto(int WarehouseId, string WarehouseName, decimal Quantity);

/// <summary>A return of the invoice.</summary>
/// <param name="Number">Null while it is a draft.</param>
/// <param name="Status"><c>Draft</c>, <c>Confirmed</c> or <c>Cancelled</c>.</param>
/// <param name="TotalAmount">Null for a reader who may not see prices (D174).</param>
public sealed record PurchaseInvoiceReturnDto(int Id, string? Number, DateOnly Date, string Status, decimal? TotalAmount);

/// <summary>A journal entry of the invoice or the return.</summary>
public sealed record PurchaseEntryRefDto(string Number, DateOnly Date, string Description, JournalLinkDto Link);

/// <summary>Something that happened to the invoice or the return.</summary>
/// <param name="Event"><c>Created</c>, <c>Edited</c>, <c>Confirmed</c>, <c>CancelRequested</c>, <c>CancelRejected</c> or <c>Cancelled</c>.</param>
/// <param name="Note">The reason, when it has one.</param>
public sealed record PurchaseTimelineItemDto(string Event, DateTime At, string? By, string? Note);

/// <summary>What the reader can do now; each refused one has its reason, translated.</summary>
public sealed record PurchaseInvoiceActionsDto(
    bool CanEdit, string? EditBlockedReason,
    bool CanDelete, string? DeleteBlockedReason,
    bool CanConfirm, string? ConfirmBlockedReason,
    bool CanCancel, string? CancelBlockedReason,
    bool CanRequestCancel, string? RequestCancelBlockedReason,
    bool CanReturn, string? ReturnBlockedReason);

/// <summary>What one warehouse received of an invoice, for its keeper: no prices (contract M6 §2.5, D170).</summary>
public sealed record PurchaseReceiptSlipDto(
    int InvoiceId,
    string Number,
    int WarehouseId,
    string WarehouseName,
    string SupplierName,
    string? SupplierInvoiceNumber,
    DateTime ConfirmedAt,
    string? ConfirmedBy,
    bool IsCancelled,
    decimal TotalQuantity,
    IReadOnlyList<PurchaseReceiptSlipLineDto> Lines);

/// <summary>A product of the slip.</summary>
public sealed record PurchaseReceiptSlipLineDto(int ProductId, string ProductCode, string ProductName, decimal Quantity);
