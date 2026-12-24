using Application.CommonPagination;
using Application.DTOs.Export;
using Application.DTOs.Import;
using Domain.Entities.Purchases;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.Purchases;

/// <summary>The status filter of the invoices list; the four never overlap, so their counts add up.</summary>
public enum PurchaseInvoiceStatusFilter
{
    Draft = 1,

    /// <summary>Confirmed with no cancellation waiting.</summary>
    Confirmed = 2,

    /// <summary>Confirmed, with a cancellation request waiting.</summary>
    CancelPending = 3,

    Cancelled = 4
}

/// <summary>What the list and its export filter by.</summary>
public sealed record PurchaseInvoiceFilters(
    string? Search, PurchaseInvoiceStatusFilter? Status, int? SupplierId, int? WarehouseId, DateOnly? From, DateOnly? To);

/// <summary>The invoices list (screen 22, contract M6 §2.1); all filters optional.</summary>
public sealed class PurchaseInvoiceListQuery : PageRequest
{
    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>Part of our number or of the supplier's.</summary>
    [StringLength(SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public PurchaseInvoiceStatusFilter? Status { get; set; }

    public int? SupplierId { get; set; }

    /// <summary>A warehouse that received any of it.</summary>
    public int? WarehouseId { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    /// <summary>The filters alone, shared with the export.</summary>
    public PurchaseInvoiceFilters Filters() => new(Search, Status, SupplierId, WarehouseId, From, To);
}

/// <summary>The invoices list as Excel or PDF (D59).</summary>
public sealed class PurchaseInvoiceExportQuery : ListExportQuery
{
    /// <inheritdoc cref="PurchaseInvoiceListQuery.Search" />
    [StringLength(PurchaseInvoiceListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public PurchaseInvoiceStatusFilter? Status { get; set; }

    public int? SupplierId { get; set; }

    /// <inheritdoc cref="PurchaseInvoiceListQuery.WarehouseId" />
    public int? WarehouseId { get; set; }

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    /// <inheritdoc cref="PurchaseInvoiceListQuery.Filters" />
    public PurchaseInvoiceFilters Filters() => new(Search, Status, SupplierId, WarehouseId, From, To);
}

/// <summary>A row of the invoices list.</summary>
/// <param name="Number">Null while it is a draft (D164).</param>
/// <param name="Date">The date on the supplier's paper, or the day it was entered.</param>
/// <param name="Warehouses">The warehouses that received it; empty for a draft.</param>
/// <param name="Status"><c>Draft</c>, <c>Confirmed</c> or <c>Cancelled</c>.</param>
/// <param name="CancelPending">A cancellation request is waiting.</param>
public sealed record PurchaseInvoiceListItemDto(
    int Id,
    string? Number,
    int SupplierId,
    string SupplierName,
    string? SupplierInvoiceNumber,
    DateOnly Date,
    decimal? TotalAmount,
    IReadOnlyList<string> Warehouses,
    string Status,
    bool CancelPending,
    string? LastChangeBy,
    DateTime LastChangeAt);

/// <summary>How many invoices, and their total; the total is null for a reader who may not see prices (D174).</summary>
public sealed record PurchaseCountTotalDto(int Count, decimal? Total);

/// <summary>How many invoices.</summary>
public sealed record PurchaseCountDto(int Count);

/// <summary>The tiles above the list: they follow the supplier, warehouse and period, not the status or the search.</summary>
public sealed record PurchaseInvoiceSummaryDto(
    PurchaseCountTotalDto Draft, PurchaseCountTotalDto Confirmed, PurchaseCountDto CancelPending, PurchaseCountDto Cancelled);

/// <summary><c>GET /api/purchase-invoices</c>: one page and the summary.</summary>
public sealed record PurchaseInvoiceListDto(PagedResult<PurchaseInvoiceListItemDto> Invoices, PurchaseInvoiceSummaryDto Summary);

/// <summary>The keys of the invoices export columns.</summary>
public static class PurchaseInvoiceExportColumns
{
    public const string Number = "number";
    public const string Supplier = "supplier";
    public const string SupplierInvoiceNumber = "supplierInvoiceNumber";
    public const string Date = "date";
    public const string Total = "total";
    public const string Warehouses = "warehouses";
    public const string Status = "status";
    public const string LastChange = "lastChange";

    /// <summary>Every column, in the table's order.</summary>
    public static readonly IReadOnlyList<string> All =
        [Number, Supplier, SupplierInvoiceNumber, Date, Total, Warehouses, Status, LastChange];
}

/// <summary>One line of a draft being saved.</summary>
public sealed class PurchaseLineRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? ProductId { get; set; }

    /// <summary>Above zero, three decimals at most.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public decimal? Quantity { get; set; }

    /// <summary>Before any discount; zero = free goods.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public decimal? UnitPrice { get; set; }

    [EnumDataType(typeof(DiscountType), ErrorMessage = "Common.InvalidValue")]
    [JsonConverter(typeof(JsonStringEnumConverter<DiscountType>))]
    public DiscountType? DiscountType { get; set; }

    public decimal? DiscountValue { get; set; }
}

/// <summary>A new draft (screen 23, contract M6 §2.2). The server computes every amount.</summary>
public class SavePurchaseInvoiceRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public int? SupplierId { get; set; }

    /// <summary>Optional; a repeated one only warns (D168).</summary>
    [StringLength(PurchaseInvoice.SupplierInvoiceNumberMaxLength, ErrorMessage = "Common.TooLong")]
    public string? SupplierInvoiceNumber { get; set; }

    /// <summary>Not after today.</summary>
    public DateOnly? SupplierInvoiceDate { get; set; }

    [EnumDataType(typeof(DiscountType), ErrorMessage = "Common.InvalidValue")]
    [JsonConverter(typeof(JsonStringEnumConverter<DiscountType>))]
    public DiscountType? DiscountType { get; set; }

    public decimal? DiscountValue { get; set; }

    /// <summary>0–100.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public decimal? VatRate { get; set; }

    [StringLength(PurchaseInvoice.NoteMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "Purchase.NoLines")]
    public List<PurchaseLineRequest> Lines { get; set; } = [];
}

/// <summary>A draft's new content; its lines are replaced as a whole.</summary>
public sealed class UpdatePurchaseInvoiceRequest : SavePurchaseInvoiceRequest
{
    /// <summary>The version the user opened (D33).</summary>
    [Required(ErrorMessage = "Common.Required")]
    public string RowVersion { get; set; } = string.Empty;
}

/// <summary>The latest invoice of the same supplier with the same number (D168); a warning only.</summary>
/// <param name="Number">Null when that invoice is a draft.</param>
/// <param name="Date">As in the list.</param>
/// <param name="Status"><c>Draft</c> or <c>Confirmed</c>.</param>
public sealed record SupplierNumberUseDto(int Id, string? Number, DateOnly Date, string Status);

/// <summary>What a product last cost, before any discount, from any supplier.</summary>
/// <param name="Date">The day that invoice was confirmed.</param>
public sealed record LastPurchasePriceDto(int ProductId, decimal UnitPrice, DateOnly Date);

/// <summary>A valid row of the lines file, ready for the form.</summary>
public sealed record ImportedPurchaseLineDto(
    int ProductId, string ProductCode, string ProductName, decimal Quantity, decimal UnitPrice, decimal? DiscountPercent);

/// <summary>The read lines file: every row with its errors, and the valid ones as lines. Nothing is saved (contract M6 §2.6).</summary>
public sealed record PurchaseLinesImportDto : ImportPreviewDto
{
    /// <summary>The engine's review plus the lines.</summary>
    public PurchaseLinesImportDto(ImportPreviewDto preview, IReadOnlyList<ImportedPurchaseLineDto> lines) : base(preview)
        => Lines = lines;

    /// <summary>The valid rows, in the file's order.</summary>
    public IReadOnlyList<ImportedPurchaseLineDto> Lines { get; }
}
