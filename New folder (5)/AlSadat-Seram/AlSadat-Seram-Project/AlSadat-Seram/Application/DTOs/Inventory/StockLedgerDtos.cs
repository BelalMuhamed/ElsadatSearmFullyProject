using Domain.Enums;

namespace Application.DTOs.Inventory;

/// <summary>One movement for <c>IStockLedger.ApplyAsync</c>.</summary>
/// <param name="ProductId">The product.</param>
/// <param name="WarehouseId">The warehouse whose balance moves.</param>
/// <param name="Type">Why it moves.</param>
/// <param name="Quantity">Signed: in is positive, out is negative; never zero.</param>
/// <param name="UnitCost">Required for an incoming line (purchase price, opening cost, original sale cost…); ignored when out.</param>
/// <param name="CounterpartWarehouseId">The other warehouse of a transfer.</param>
public sealed record StockMovementLine(
    int ProductId,
    int WarehouseId,
    StockMovementType Type,
    decimal Quantity,
    decimal? UnitCost = null,
    int? CounterpartWarehouseId = null);

/// <summary>The movements of one document, applied in order.</summary>
/// <param name="SourceType">The document's kind; null for the opening balance.</param>
/// <param name="SourceId">The document's id; null for the opening balance.</param>
/// <param name="SourceNumber">The document's printed number (<c>JE-…</c> for the opening balance).</param>
/// <param name="Lines">At least one line; two lines on the same (warehouse, product) apply one after the other.</param>
/// <param name="AlertLowStock">False when emptying a warehouse that closes: running out there is the point.</param>
public sealed record StockMovementBatch(
    DocumentType? SourceType,
    int? SourceId,
    string SourceNumber,
    IReadOnlyList<StockMovementLine> Lines,
    bool AlertLowStock = true);

/// <summary>What one line did, in the batch's order.</summary>
/// <param name="ProductId">The product.</param>
/// <param name="WarehouseId">The warehouse.</param>
/// <param name="UnitCost">The cost it moved at: the given cost when in, the average cost when out (for the document's entry).</param>
/// <param name="BalanceAfter">The balance after it.</param>
public sealed record StockMovementResult(int ProductId, int WarehouseId, decimal UnitCost, decimal BalanceAfter);
