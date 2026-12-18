using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Entities.Finance;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities;

/// <summary>
/// A stock count of one warehouse (contract M4 §1.9). While it runs the warehouse is
/// <see cref="WarehouseStatus.Counting"/> and accepts no movement (D127), so the book quantities taken
/// at the start stay true. One running count per warehouse.
/// </summary>
public class StockCount : BaseEntity, IAuditedEntity
{
    public const int NumberMaxLength = 30;
    public const int CancelReasonMaxLength = 300;

    /// <summary><c>CNT-0013</c>, taken when it starts (D31).</summary>
    public string Number { get; set; } = string.Empty;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public StockCountStatus Status { get; set; } = StockCountStatus.InProgress;

    public DateTime StartedAt { get; set; }
    public string? StartedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }

    public DateTime? CancelledAt { get; set; }
    public string? CancelledBy { get; set; }
    public string? CancelReason { get; set; }

    /// <summary>The adjustment entry; null while running, or when the differences had no value.</summary>
    public int? JournalEntryId { get; set; }
    public JournalEntries? JournalEntry { get; set; }

    /// <summary>When the approvers were told that every line is counted; sent once per count (D136).</summary>
    public DateTime? ReadyNotifiedAt { get; set; }

    public List<StockCountLine> Lines { get; set; } = [];

    /// <summary>Optimistic concurrency (D33).</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>One product of a count.</summary>
public class StockCountLine
{
    public const int NoteMaxLength = 300;

    public int StockCountId { get; set; }
    public StockCount StockCount { get; set; } = null!;

    public int ProductId { get; set; }
    public Products Product { get; set; } = null!;

    /// <summary>The balance when the count started; 0 for a product added during it.</summary>
    public decimal BookQuantity { get; set; }

    /// <summary>The average cost when it started; for an added product, its last purchase cost anywhere, or 0.</summary>
    public decimal UnitCost { get; set; }

    /// <summary>What was found; null = not counted yet.</summary>
    public decimal? CountedQuantity { get; set; }

    public string? Note { get; set; }
}
