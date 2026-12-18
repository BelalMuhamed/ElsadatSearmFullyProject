using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Entities.Users;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities;

/// <summary>
/// A warehouse (contract M4 §1.4, was <c>Store</c>). Exactly one is the default; a keeper is optional and
/// may keep several warehouses.
/// </summary>
[Audited(AuditAreas.Inventory, ReferenceProperty = nameof(NameAr), Only = [nameof(NameAr), nameof(NameEn), nameof(KeeperUserId), nameof(IsDefault)])]
public class Warehouse : BaseEntity, ILocalizedName, IAuditedEntity
{
    /// <inheritdoc />
    public string NameAr { get; set; } = string.Empty;

    /// <inheritdoc />
    public string? NameEn { get; set; }

    /// <summary>The user who keeps the warehouse; null = none.</summary>
    public string? KeeperUserId { get; set; }
    public ApplicationUser? Keeper { get; set; }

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
