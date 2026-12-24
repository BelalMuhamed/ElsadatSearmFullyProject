using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Export;
using Domain.Entities.Purchases;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Purchases;

/// <summary>The status filter of the returns list; the four never overlap.</summary>
public enum PurchaseReturnStatusFilter
{
    Draft = 1,

    /// <summary>Confirmed with no cancellation waiting.</summary>
    Confirmed = 2,

    /// <summary>Confirmed, with a cancellation request waiting.</summary>
    CancelPending = 3,

    Cancelled = 4
}

/// <summary>What the list and its export filter by.</summary>
public sealed record PurchaseReturnFilters(
    string? Search, PurchaseReturnStatusFilter? Status, int? SupplierId, int? WarehouseId, DateOnly? From, DateOnly? To);

/// <summary>The returns list (contract M6 §2.7); all filters optional.</summary>
public sealed class PurchaseReturnListQuery : PageRequest
{
    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>Part of the return's number or of its invoice's.</summary>
    [StringLength(SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public PurchaseReturnStatusFilter? Status { get; set; }

    public int? SupplierId { get; set; }

    /// <summary>A warehouse any of it leaves.</summary>
    public int? WarehouseId { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    /// <summary>The filters alone, shared with the export.</summary>
    public PurchaseReturnFilters Filters() => new(Search, Status, SupplierId, WarehouseId, From, To);
}

/// <summary>The returns list as Excel or PDF (D59).</summary>
public sealed class PurchaseReturnExportQuery : ListExportQuery
{
    /// <inheritdoc cref="PurchaseReturnListQuery.Search" />
    [StringLength(PurchaseReturnListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public PurchaseReturnStatusFilter? Status { get; set; }

    public int? SupplierId { get; set; }

    /// <inheritdoc cref="PurchaseReturnListQuery.WarehouseId" />
    public int? WarehouseId { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    /// <inheritdoc cref="PurchaseReturnListQuery.Filters" />
    public PurchaseReturnFilters Filters() => new(Search, Status, SupplierId, WarehouseId, From, To);
}

/// <summary>A row of the returns list.</summary>
/// <param name="Number">Null while it is a draft.</param>
/// <param name="Date">The day it was confirmed, or the day a draft was prepared.</param>
/// <param name="Status"><c>Draft</c>, <c>Confirmed</c> or <c>Cancelled</c>.</param>
/// <param name="TotalAmount">Null for a reader who may not see prices (D174).</param>
/// <param name="CancelPending">A cancellation request is waiting.</param>
public sealed record PurchaseReturnListItemDto(
    int Id,
    string? Number,
    DateOnly Date,
    int InvoiceId,
    string InvoiceNumber,
    string SupplierName,
    IReadOnlyList<string> Warehouses,
    decimal? TotalAmount,
    string Reason,
    string Status,
    bool CancelPending,
    string? CreatedBy);

/// <summary>The keys of the returns export columns.</summary>
public static class PurchaseReturnExportColumns
{
    public const string Number = "number";
    public const string Date = "date";
    public const string Invoice = "invoice";
    public const string Supplier = "supplier";
    public const string Warehouses = "warehouses";
    public const string Total = "total";
    public const string Reason = "reason";
    public const string Status = "status";
    public const string CreatedBy = "createdBy";

    /// <summary>Every column, in the table's order.</summary>
    public static readonly IReadOnlyList<string> All =
        [Number, Date, Invoice, Supplier, Warehouses, Total, Reason, Status, CreatedBy];
}

/// <summary>How much of an invoice line leaves one warehouse.</summary>
public sealed class PurchaseReturnLineRequest
{
    /// <summary>The invoice line.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public int? LineId { get; set; }

    [Required(ErrorMessage = "Common.Required")]
    public int? WarehouseId { get; set; }

    /// <summary>Above zero, three decimals at most.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public decimal? Quantity { get; set; }
}

/// <summary>A return to preview, or to save (screen 25, contract M6 §2.7). The server computes every amount.</summary>
public class SavePurchaseReturnRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? PurchaseInvoiceId { get; set; }

    /// <summary>Needed to save, not to preview.</summary>
    [StringLength(PurchaseReturn.ReasonMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Reason { get; set; }

    [Required(ErrorMessage = "PurchaseReturn.NoLines")]
    [MaxLength(PurchaseReceiptsRequest.MaxReceipts, ErrorMessage = "Common.TooLong")]
    public List<PurchaseReturnLineRequest> Lines { get; set; } = [];

    /// <summary>Confirm it at once instead of leaving a draft; needs <c>Purchases.Returns.Confirm</c>.</summary>
    public bool Confirm { get; set; }

    /// <summary>The lines as the calculation reads them.</summary>
    public List<ReturnShare> Shares() => Lines.ConvertAll(l => new ReturnShare(l.LineId!.Value, l.WarehouseId!.Value, l.Quantity!.Value));
}

/// <summary>A draft's new content; its lines are replaced as a whole.</summary>
public sealed class UpdatePurchaseReturnRequest : SavePurchaseReturnRequest
{
    /// <summary>The version the user opened (D33).</summary>
    [Required(ErrorMessage = "Common.Required")]
    public string RowVersion { get; set; } = string.Empty;
}

/// <summary>Why a confirmed return is cancelled, by whoever may cancel it or in a request to them.</summary>
public sealed class CancelPurchaseReturnRequest
{
    [StringLength(PurchaseReturn.CancelReasonMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Reason { get; set; }
}

/// <summary>The saved return; both numbers are null for a draft.</summary>
/// <param name="JournalEntryNumber">Also null when free goods that cost nothing went back.</param>
public sealed record SavedPurchaseReturnDto(int Id, string? Number, string? JournalEntryNumber);

/// <summary>The cancelled return.</summary>
/// <param name="ReversalNumber">The entry that reverses its confirmation; null when it had none.</param>
public sealed record CancelledPurchaseReturnDto(string? ReversalNumber);

/// <summary>What can go back of an invoice now (contract M6 §2.7).</summary>
public sealed record ReturnableInvoiceDto(
    int InvoiceId, string InvoiceNumber, int SupplierId, string SupplierName, decimal VatRate, IReadOnlyList<ReturnableLineDto> Lines);

/// <summary>An invoice line in the return form.</summary>
/// <param name="Returned">What went back in confirmed returns.</param>
/// <param name="MaxQuantity">The lesser of what didn't go back yet and what the open warehouses hold.</param>
/// <param name="UnitPrice">What one unit was bought at, after every discount.</param>
/// <param name="BlockedReason">Why nothing of it can go back, translated.</param>
/// <param name="Warehouses">Those holding it, in the order to take from; the blocked ones last.</param>
public sealed record ReturnableLineDto(
    int LineId,
    int ProductId,
    string ProductCode,
    string ProductName,
    decimal Purchased,
    decimal Returned,
    decimal MaxQuantity,
    decimal UnitPrice,
    string? BlockedReason,
    IReadOnlyList<ReturnableWarehouseDto> Warehouses);

/// <summary>A warehouse holding the product.</summary>
/// <param name="BlockedReason">Why nothing can leave it now, translated.</param>
public sealed record ReturnableWarehouseDto(int Id, string Name, decimal Available, string? BlockedReason);

/// <summary>What the return is worth and the entry confirming it now would post; nothing is written.</summary>
/// <param name="CostDifference">Null, like <paramref name="Entry"/>, for a reader who may not see costs.</param>
public sealed record PurchaseReturnPreviewDto(
    decimal NetAmount, decimal VatAmount, decimal TotalAmount, decimal? CostDifference, PurchaseEntryPreviewDto? Entry);

/// <summary>A return with everything its page and its edit form show; the amounts are null for a reader who may not see prices (D174).</summary>
/// <param name="CostDifference">Above zero is a gain. Null for a draft, and for a reader who may not see costs.</param>
/// <param name="Entries">The confirmation's entry and its reversal.</param>
public sealed record PurchaseReturnDetailsDto(
    int Id,
    string? Number,
    int InvoiceId,
    string InvoiceNumber,
    PurchaseSupplierDto Supplier,
    DateOnly Date,
    string Status,
    string Reason,
    decimal? NetAmount,
    decimal? VatAmount,
    decimal? TotalAmount,
    decimal? CostDifference,
    string? CancelReason,
    PurchaseCancelPendingDto? CancelPending,
    IReadOnlyList<PurchaseReturnLineDto> Lines,
    IReadOnlyList<PurchaseEntryRefDto> Entries,
    IReadOnlyList<PurchaseTimelineItemDto> Timeline,
    PurchaseReturnActionsDto Actions,
    string RowVersion);

/// <summary>An invoice line of the return, over every warehouse it leaves.</summary>
public sealed record PurchaseReturnLineDto(
    int LineId,
    int ProductId,
    string ProductCode,
    string ProductName,
    decimal Quantity,
    decimal? UnitPrice,
    decimal? NetAmount,
    IReadOnlyList<PurchaseReturnShareDto> Warehouses);

/// <summary>What leaves one warehouse.</summary>
/// <param name="UnitCost">The average cost it left at; null for a draft, and for a reader who may not see costs.</param>
public sealed record PurchaseReturnShareDto(int WarehouseId, string WarehouseName, decimal Quantity, decimal? UnitCost);

/// <summary>What the reader can do now; each refused one has its reason, translated.</summary>
public sealed record PurchaseReturnActionsDto(
    bool CanEdit, string? EditBlockedReason,
    bool CanDelete, string? DeleteBlockedReason,
    bool CanConfirm, string? ConfirmBlockedReason,
    bool CanCancel, string? CancelBlockedReason,
    bool CanRequestCancel, string? RequestCancelBlockedReason);

/// <summary>What leaves one warehouse in a return, for its keeper: no prices (contract M6 §2.5, D170).</summary>
public sealed record PurchaseReturnSlipDto(
    int ReturnId,
    string Number,
    int WarehouseId,
    string WarehouseName,
    string SupplierName,
    string InvoiceNumber,
    string Reason,
    DateTime ConfirmedAt,
    string? ConfirmedBy,
    bool IsCancelled,
    decimal TotalQuantity,
    IReadOnlyList<PurchaseReceiptSlipLineDto> Lines);
