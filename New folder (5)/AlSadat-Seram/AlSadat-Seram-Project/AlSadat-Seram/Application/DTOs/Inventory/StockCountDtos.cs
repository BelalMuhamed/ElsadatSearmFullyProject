using Application.CommonPagination;
using Domain.Entities;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Inventory;

/// <summary>The counts list filters (contract M4 §2.7).</summary>
public sealed class StockCountListQuery : PageRequest
{
    public int? WarehouseId { get; set; }

    [EnumDataType(typeof(StockCountStatus), ErrorMessage = "Common.InvalidValue")]
    public StockCountStatus? Status { get; set; }

    /// <summary>Started on this day or later (company time).</summary>
    public DateOnly? From { get; set; }

    /// <summary>Started on this day or before.</summary>
    public DateOnly? To { get; set; }
}

/// <summary>A row of the counts list, newest first.</summary>
/// <param name="Status">The <see cref="StockCountStatus"/> name.</param>
/// <param name="DifferenceCount">Counted lines that differ from the book.</param>
/// <param name="NetDifferenceValue">Their net value at cost; null without <c>Inventory.Stock.ViewCost</c>.</param>
public sealed record StockCountListItemDto(
    int Id,
    string Number,
    string WarehouseName,
    string Status,
    DateTime StartedAt,
    string? StartedBy,
    DateTime? ApprovedAt,
    int LineCount,
    int DifferenceCount,
    decimal? NetDifferenceValue);

/// <summary>The totals above the sheet; the values are null without <c>Inventory.Stock.ViewCost</c>.</summary>
public sealed record StockCountSummaryDto(
    int Matching,
    int ShortItems,
    decimal ShortQuantity,
    decimal? ShortValue,
    int OverItems,
    decimal OverQuantity,
    decimal? OverValue,
    decimal? NetValue);

/// <summary>One product of the count.</summary>
/// <param name="CountedQuantity">Null = not counted yet.</param>
/// <param name="Difference">Counted − book; null until counted.</param>
/// <param name="UnitCost">So the screen values the difference while typing; null without <c>Inventory.Stock.ViewCost</c>.</param>
/// <param name="DifferenceValue">Null until counted, or without <c>Inventory.Stock.ViewCost</c>.</param>
public sealed record StockCountLineDto(
    int ProductId,
    string Code,
    string Name,
    decimal BookQuantity,
    decimal? CountedQuantity,
    decimal? Difference,
    decimal? UnitCost,
    decimal? DifferenceValue,
    string? Note);

/// <summary>A count with its sheet (screen 34).</summary>
/// <param name="MissingNotes">Products that differ without a note: a warning, never required.</param>
/// <param name="CanApprove">Running and every line counted.</param>
/// <param name="ApproveBlockedReason">Why not, translated.</param>
/// <param name="Lines">By name; only the differing ones with <c>differencesOnly</c>.</param>
public sealed record StockCountDto(
    int Id,
    string Number,
    int WarehouseId,
    string WarehouseName,
    string Status,
    DateTime StartedAt,
    string? StartedBy,
    DateTime? ApprovedAt,
    string? ApprovedBy,
    DateTime? CancelledAt,
    string? CancelledBy,
    string? CancelReason,
    int? JournalEntryId,
    string? JournalEntryNumber,
    int CountedLines,
    int TotalLines,
    StockCountSummaryDto Summary,
    IReadOnlyList<string> MissingNotes,
    bool CanApprove,
    string? ApproveBlockedReason,
    IReadOnlyList<StockCountLineDto> Lines);

/// <summary>«ابدأ جرد».</summary>
public sealed class StartStockCountRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? WarehouseId { get; set; }
}

/// <summary>The lines that changed on the sheet.</summary>
public sealed class SaveStockCountLinesRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public List<SaveStockCountLineRequest> Lines { get; set; } = [];
}

/// <summary>One line as it is on the sheet now: both values replace the saved ones.</summary>
public sealed class SaveStockCountLineRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? ProductId { get; set; }

    /// <summary>Zero or more, up to three decimals; null = not counted.</summary>
    public decimal? CountedQuantity { get; set; }

    [MaxLength(StockCountLine.NoteMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Note { get; set; }
}

/// <summary>Adds a product the warehouse has no stock line for.</summary>
public sealed class AddStockCountLineRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? ProductId { get; set; }
}

/// <summary>Cancels a running count.</summary>
public sealed class CancelStockCountRequest
{
    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(StockCount.CancelReasonMaxLength, ErrorMessage = "Common.TooLong")]
    public string Reason { get; set; } = string.Empty;
}
