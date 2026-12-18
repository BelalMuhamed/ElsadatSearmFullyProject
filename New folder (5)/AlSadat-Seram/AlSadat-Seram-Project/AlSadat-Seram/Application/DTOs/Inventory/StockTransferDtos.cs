using Application.CommonPagination;
using Domain.Entities;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Inventory;

/// <summary>The transfers list filters (contract M4 §2.6); all optional, all in the URL (D58).</summary>
public sealed class StockTransferListQuery : PageRequest
{
    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>Transfers out of or into this warehouse.</summary>
    public int? WarehouseId { get; set; }

    /// <summary>First day included (company time).</summary>
    public DateOnly? From { get; set; }

    /// <summary>Last day included.</summary>
    public DateOnly? To { get; set; }

    /// <summary>Part of the transfer number or of a product's name, or the start of its code.</summary>
    [StringLength(SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }
}

/// <summary>A row of the transfers list, newest first.</summary>
/// <param name="Date">When it was confirmed (UTC).</param>
/// <param name="Reason">The <see cref="TransferReason"/> name.</param>
/// <param name="ItemCount">How many products moved.</param>
/// <param name="CreatedBy">Who confirmed it.</param>
public sealed record StockTransferListItemDto(
    int Id,
    string Number,
    DateTime Date,
    string FromName,
    string ToName,
    string Reason,
    int ItemCount,
    decimal TotalQuantity,
    string? CreatedBy);

/// <summary>One product of a transfer.</summary>
/// <param name="UnitCost">The cost it moved at; null without <c>Inventory.Stock.ViewCost</c>.</param>
public sealed record StockTransferLineDto(int ProductId, string Code, string Name, decimal Quantity, decimal? UnitCost);

/// <summary>A transfer with its lines (contract M4 §2.6).</summary>
public sealed record StockTransferDto(
    int Id,
    string Number,
    DateTime Date,
    int FromWarehouseId,
    string FromName,
    int ToWarehouseId,
    string ToName,
    string Reason,
    string? Note,
    decimal TotalQuantity,
    string? CreatedBy,
    IReadOnlyList<StockTransferLineDto> Lines);

/// <summary>«أكّد التحويل» (screen 33): confirmed at once, there is no draft.</summary>
public sealed class CreateStockTransferRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? FromWarehouseId { get; set; }

    [Required(ErrorMessage = "Common.Required")]
    public int? ToWarehouseId { get; set; }

    [MaxLength(StockTransfer.NoteMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Note { get; set; }

    /// <summary>At least one; a product appears once.</summary>
    public List<CreateStockTransferLineRequest> Lines { get; set; } = [];
}

/// <summary>A product and how much of it moves.</summary>
public sealed class CreateStockTransferLineRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? ProductId { get; set; }

    /// <summary>Above zero, up to three decimals (D124).</summary>
    [Required(ErrorMessage = "Common.Required")]
    public decimal? Quantity { get; set; }
}

/// <summary>A document just created: its id and printed number.</summary>
public sealed record CreatedDocumentDto(int Id, string Number);

/// <summary>A transfer for <c>IStockTransferService.TransferAsync</c>, which checks it.</summary>
/// <param name="Reason">Closing a warehouse also moves its inactive products.</param>
public sealed record StockTransferDraft(
    int FromWarehouseId,
    int ToWarehouseId,
    TransferReason Reason,
    string? Note,
    IReadOnlyList<StockTransferDraftLine> Lines);

/// <summary>One product of a <see cref="StockTransferDraft"/>.</summary>
public sealed record StockTransferDraftLine(int ProductId, decimal Quantity);
