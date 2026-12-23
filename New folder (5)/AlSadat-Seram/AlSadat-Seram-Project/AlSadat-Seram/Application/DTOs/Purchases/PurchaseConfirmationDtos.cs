using Application.Common;
using Domain.Entities.Purchases;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Purchases;

/// <summary>How much of a line one warehouse receives.</summary>
public sealed class PurchaseReceiptRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? LineId { get; set; }

    [Required(ErrorMessage = "Common.Required")]
    public int? WarehouseId { get; set; }

    /// <summary>Above zero, three decimals at most.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public decimal? Quantity { get; set; }
}

/// <summary>The split to preview (screen 24, contract M6 §2.3); it may be incomplete or empty.</summary>
public class PurchaseReceiptsRequest
{
    /// <summary>The most receipts one request holds: every line in several warehouses.</summary>
    public const int MaxReceipts = 5000;

    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(MaxReceipts, ErrorMessage = "Common.TooLong")]
    public List<PurchaseReceiptRequest> Receipts { get; set; } = [];

    /// <summary>The receipts as the calculation reads them.</summary>
    public List<ReceiptShare> Shares() => Receipts.ConvertAll(r => new ReceiptShare(r.LineId!.Value, r.WarehouseId!.Value, r.Quantity!.Value));
}

/// <summary>The confirmation: the split must cover every line.</summary>
public sealed class ConfirmPurchaseInvoiceRequest : PurchaseReceiptsRequest
{
    /// <summary>The version the user opened (D33).</summary>
    [Required(ErrorMessage = "Common.Required")]
    public string RowVersion { get; set; } = string.Empty;
}

/// <summary>Why a confirmed invoice is cancelled, by whoever may cancel it or in a request to them.</summary>
public sealed class CancelPurchaseInvoiceRequest
{
    [StringLength(PurchaseInvoice.CancelReasonMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Reason { get; set; }
}

/// <summary>What confirming with this split would do; nothing is written.</summary>
/// <param name="IsComplete">Every line is fully allocated.</param>
/// <param name="Entry">Null until <paramref name="IsComplete"/>.</param>
/// <param name="DuplicateOf">Another invoice of the supplier with the same paper number (D168); a warning.</param>
public sealed record PurchaseConfirmPreviewDto(
    bool IsComplete,
    IReadOnlyList<PurchaseConfirmLineDto> Lines,
    IReadOnlyList<PurchaseConfirmWarehouseDto> Warehouses,
    PurchaseEntryPreviewDto? Entry,
    SupplierNumberUseDto? DuplicateOf);

/// <summary>A line and what is still without a warehouse.</summary>
public sealed record PurchaseConfirmLineDto(
    int LineId, int ProductId, string ProductName, string ProductCode, decimal Quantity, decimal Allocated, decimal Remaining, decimal UnitCost);

/// <summary>A warehouse of the split.</summary>
/// <param name="BlockedReason">Why it can't receive now, translated.</param>
public sealed record PurchaseConfirmWarehouseDto(
    int WarehouseId, string WarehouseName, IReadOnlyList<string> Keepers, string? BlockedReason, IReadOnlyList<PurchaseConfirmStockDto> Products);

/// <summary>A product's stock in a warehouse before and after.</summary>
public sealed record PurchaseConfirmStockDto(
    int ProductId, decimal Incoming, decimal QuantityBefore, decimal QuantityAfter, decimal AvgCostBefore, decimal AvgCostAfter);

/// <summary>The entry confirming would post.</summary>
public sealed record PurchaseEntryPreviewDto(IReadOnlyList<PurchaseEntryLineDto> Lines, decimal TotalDebit, decimal TotalCredit);

/// <summary>One line of it; one of the two amounts is null.</summary>
public sealed record PurchaseEntryLineDto(string AccountName, string? Note, decimal? Debit, decimal? Credit);

/// <summary>The confirmed invoice.</summary>
public sealed record ConfirmedPurchaseInvoiceDto(int Id, string Number, string JournalEntryNumber);

/// <summary>The cancelled invoice.</summary>
/// <param name="ReversalNumber">The entry that reverses its confirmation.</param>
public sealed record CancelledPurchaseInvoiceDto(string ReversalNumber);
