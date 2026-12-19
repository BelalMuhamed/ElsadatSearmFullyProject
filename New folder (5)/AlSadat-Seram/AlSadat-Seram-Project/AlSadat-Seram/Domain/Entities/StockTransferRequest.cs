using Domain.Common;
using Domain.Entities.Commonitems;

namespace Domain.Entities;

/// <summary>
/// Goods someone asks out of a warehouse they don't keep (D146). No stock moves and nothing is held
/// while it waits (D147). Its state and reason are on its <c>ApprovalRequest</c>
/// (<c>ApprovalType.StockTransfer</c>, <c>SubjectId</c> = this id); approving it makes the transfer.
/// </summary>
public class StockTransferRequest : BaseEntity, IAuditedEntity
{
    public int FromWarehouseId { get; set; }
    public Warehouse FromWarehouse { get; set; } = null!;

    public int ToWarehouseId { get; set; }
    public Warehouse ToWarehouse { get; set; } = null!;

    /// <summary>The transfer its approval made; null before that.</summary>
    public int? StockTransferId { get; set; }
    public StockTransfer? StockTransfer { get; set; }

    public List<StockTransferRequestLine> Lines { get; set; } = [];

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>One product asked for; a product appears once per request.</summary>
public class StockTransferRequestLine
{
    public int StockTransferRequestId { get; set; }
    public StockTransferRequest StockTransferRequest { get; set; } = null!;

    public int ProductId { get; set; }
    public Products Product { get; set; } = null!;

    /// <summary>What was asked for; it never changes.</summary>
    public decimal Quantity { get; set; }

    /// <summary>What the approver let go, less or more than <see cref="Quantity"/> (D148, D149); null before the approval.</summary>
    public decimal? ApprovedQuantity { get; set; }
}
