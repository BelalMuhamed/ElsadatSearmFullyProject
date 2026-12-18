using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// A confirmed transfer between two warehouses (contract M4 §1.8). It is never edited or cancelled:
/// a mistake is corrected by a transfer the other way. It has no journal entry, as both warehouses
/// share the inventory account.
/// </summary>
public class StockTransfer : BaseEntity, IAuditedEntity
{
    public const int NumberMaxLength = 30;
    public const int NoteMaxLength = 500;

    /// <summary><c>TR-0094</c>, taken when it is confirmed (D31).</summary>
    public string Number { get; set; } = string.Empty;

    public int FromWarehouseId { get; set; }
    public Warehouse FromWarehouse { get; set; } = null!;

    public int ToWarehouseId { get; set; }
    public Warehouse ToWarehouse { get; set; } = null!;

    public TransferReason Reason { get; set; } = TransferReason.Normal;

    public string? Note { get; set; }

    public List<StockTransferLine> Lines { get; set; } = [];

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>One product of a transfer; a product appears once per transfer.</summary>
public class StockTransferLine
{
    public int StockTransferId { get; set; }
    public StockTransfer StockTransfer { get; set; } = null!;

    public int ProductId { get; set; }
    public Products Product { get; set; } = null!;

    public decimal Quantity { get; set; }

    /// <summary>The source's average cost at the transfer, from the stock ledger.</summary>
    public decimal UnitCost { get; set; }
}
