using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// One line of the stock ledger (contract M4 §1.6): every change of <see cref="Stock"/> writes one,
/// through <c>IStockLedger</c> only, in the same transaction. Append-only: a row is never changed or
/// deleted (<c>StockMovementGuardInterceptor</c>); a cancelled document adds
/// <see cref="StockMovementType.Cancellation"/> rows the other way.
/// </summary>
public class StockMovement
{
    public const int SourceNumberMaxLength = 30;
    public const int CreatedByNameMaxLength = 200;

    public long Id { get; set; }

    public int ProductId { get; set; }
    public Products Product { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public StockMovementType Type { get; set; }

    /// <summary>Signed: in is positive, out is negative; never zero.</summary>
    public decimal Quantity { get; set; }

    /// <summary>The unit cost the movement was made at (out = the average cost at that moment).</summary>
    public decimal UnitCost { get; set; }

    /// <summary>The (warehouse, product) balance after this movement; the stock card reads it as is.</summary>
    public decimal BalanceAfter { get; set; }

    /// <summary>The (warehouse, product) average cost after this movement.</summary>
    public decimal AvgCostAfter { get; set; }

    /// <summary>The document's kind; null for the opening balance (its entry number is in <see cref="SourceNumber"/>).</summary>
    public DocumentType? SourceType { get; set; }

    /// <summary>The document's id; null for the opening balance.</summary>
    public int? SourceId { get; set; }

    /// <summary>The document's number as printed (<c>INV-0012</c>, <c>TR-0088</c>; <c>JE-…</c> for the opening balance).</summary>
    public string SourceNumber { get; set; } = string.Empty;

    /// <summary>The other warehouse of a transfer («تحويل وارد من السادات»); null otherwise.</summary>
    public int? CounterpartWarehouseId { get; set; }
    public Warehouse? CounterpartWarehouse { get; set; }

    /// <summary>When it happened (UTC, server time).</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>The user who made it, from the token; null when the system did.</summary>
    public string? CreatedByUserId { get; set; }

    /// <summary>That user's name when it happened, shown on the stock card as is.</summary>
    public string? CreatedByName { get; set; }
}
