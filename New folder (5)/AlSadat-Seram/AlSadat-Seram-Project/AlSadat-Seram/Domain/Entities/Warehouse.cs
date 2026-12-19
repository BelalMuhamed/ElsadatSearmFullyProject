using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities;

/// <summary>
/// A warehouse (contract M4 §1.4, was <c>Store</c>). Exactly one is the default. Its keepers
/// (D150) are logged by their own event, not diffed here.
/// </summary>
[Audited(AuditAreas.Inventory, ReferenceProperty = nameof(NameAr), Only = [nameof(NameAr), nameof(NameEn), nameof(IsDefault)])]
public class Warehouse : BaseEntity, ILocalizedName, IAuditedEntity
{
    /// <inheritdoc />
    public string NameAr { get; set; } = string.Empty;

    /// <inheritdoc />
    public string? NameEn { get; set; }

    /// <summary>The users who keep the warehouse; may be empty.</summary>
    public ICollection<WarehouseKeeper> Keepers { get; set; } = [];

    /// <summary>The warehouse documents start from; exactly one.</summary>
    public bool IsDefault { get; set; }

    /// <summary>
    /// Changed only by a count and by deactivate/activate, never by the edit form. Not diffed in the change log:
    /// deactivating and activating write their own events, and counts are documents (contract M4 §3.2).
    /// </summary>
    public WarehouseStatus Status { get; set; } = WarehouseStatus.Active;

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
