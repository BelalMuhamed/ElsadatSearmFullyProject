using Application.CommonPagination;
using Application.DTOs.Export;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Inventory;

/// <summary>One product in one warehouse over a period (contract M4 §2.5).</summary>
public interface IStockCardScope
{
    /// <summary>The product.</summary>
    int? ProductId { get; }

    /// <summary>The warehouse; the screen always picks one.</summary>
    int? WarehouseId { get; }

    /// <summary>First day included (company time); default the first day of this month.</summary>
    DateOnly? From { get; }

    /// <summary>Last day included; default today.</summary>
    DateOnly? To { get; }
}

/// <summary>A page of the stock card.</summary>
public sealed class StockCardQuery : PageRequest, IStockCardScope
{
    /// <inheritdoc />
    [Required(ErrorMessage = "Common.Required")]
    public int? ProductId { get; set; }

    /// <inheritdoc />
    [Required(ErrorMessage = "Common.Required")]
    public int? WarehouseId { get; set; }

    /// <inheritdoc />
    public DateOnly? From { get; set; }

    /// <inheritdoc />
    public DateOnly? To { get; set; }
}

/// <summary>The stock card on A4, every line of the period (up to 5000).</summary>
public sealed class StockCardPrintQuery : IStockCardScope
{
    /// <inheritdoc />
    [Required(ErrorMessage = "Common.Required")]
    public int? ProductId { get; set; }

    /// <inheritdoc />
    [Required(ErrorMessage = "Common.Required")]
    public int? WarehouseId { get; set; }

    /// <inheritdoc />
    public DateOnly? From { get; set; }

    /// <inheritdoc />
    public DateOnly? To { get; set; }
}

/// <summary>The stock card as Excel or PDF: the opening balance first (D59).</summary>
public sealed class StockCardExportQuery : IStockCardScope
{
    /// <inheritdoc />
    [Required(ErrorMessage = "Common.Required")]
    public int? ProductId { get; set; }

    /// <inheritdoc />
    [Required(ErrorMessage = "Common.Required")]
    public int? WarehouseId { get; set; }

    /// <inheritdoc />
    public DateOnly? From { get; set; }

    /// <inheritdoc />
    public DateOnly? To { get; set; }

    public ExportFormat Format { get; set; } = ExportFormat.Excel;

    /// <summary>Column keys separated by commas (<see cref="StockCardColumns"/>); empty = all.</summary>
    public string? Columns { get; set; }
}

/// <summary>The columns of the stock card export.</summary>
public static class StockCardColumns
{
    public const string OccurredAt = "occurredAt";
    public const string Type = "type";
    public const string Document = "document";
    public const string In = "in";
    public const string Out = "out";
    public const string Balance = "balance";
    public const string UnitCost = "unitCost";
    public const string By = "by";

    /// <summary>Every column, in the screen's order.</summary>
    public static IReadOnlyList<string> All { get; } = [OccurredAt, Type, Document, In, Out, Balance, UnitCost, By];
}

/// <summary>What a stock card line opens; the client maps <c>Kind</c> to its route (like D78).</summary>
/// <param name="Kind"><c>SalesInvoice</c>, <c>PurchaseInvoice</c>, <c>SalesReturn</c>, <c>StockTransfer</c>, <c>StockCount</c> or <c>JournalEntry</c> (opening balance).</param>
/// <param name="Id">The document's id.</param>
public sealed record StockCardDocumentDto(string Kind, int Id);

/// <summary>One movement on the stock card.</summary>
/// <param name="Id">The movement id (the card's order).</param>
/// <param name="OccurredAt">When (UTC).</param>
/// <param name="Type">The <c>StockMovementType</c> name.</param>
/// <param name="TypeLabel">«بيع», «تحويل وارد من السادات»…</param>
/// <param name="CounterpartWarehouse">The other warehouse of a transfer.</param>
/// <param name="DocumentNumber">The document's number as printed.</param>
/// <param name="Document">What it opens; null when nothing can be opened.</param>
/// <param name="In">Quantity in; null when out.</param>
/// <param name="Out">Quantity out; null when in.</param>
/// <param name="Balance">The balance after it.</param>
/// <param name="UnitCost">The cost it moved at; null without <c>Inventory.Stock.ViewCost</c>.</param>
/// <param name="By">Who made it; null when the system did.</param>
public sealed record StockCardLineDto(
    long Id,
    DateTime OccurredAt,
    string Type,
    string TypeLabel,
    string? CounterpartWarehouse,
    string DocumentNumber,
    StockCardDocumentDto? Document,
    decimal? In,
    decimal? Out,
    decimal Balance,
    decimal? UnitCost,
    string? By);

/// <summary>The stock card (screen 32): the balances around the period and a page of its lines.</summary>
/// <param name="OpeningBalance">The balance before the period («رصيد أول المدة»).</param>
/// <param name="ClosingBalance">The balance at the period's end.</param>
/// <param name="Lines">The period's movements, oldest first.</param>
public sealed record StockCardDto(decimal OpeningBalance, decimal ClosingBalance, PagedResult<StockCardLineDto> Lines);
