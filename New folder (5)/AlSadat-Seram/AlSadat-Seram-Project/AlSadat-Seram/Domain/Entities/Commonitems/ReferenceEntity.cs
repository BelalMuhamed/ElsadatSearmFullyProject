using Domain.Common;

namespace Domain.Entities.Commonitems;

/// <summary>
/// A reference record people pick from a list (contract M2 §1.1): a governorate, a city, a leave type,
/// a department. Named in two languages; a used one is never deleted, only deactivated, so old records
/// keep it while new ones can't pick it.
/// </summary>
public abstract class ReferenceEntity : BaseEntity, ILocalizedName, IAuditedEntity
{
    /// <inheritdoc />
    public string NameAr { get; set; } = string.Empty;

    /// <inheritdoc />
    public string? NameEn { get; set; }

    /// <summary>False = not offered in new choices.</summary>
    public bool IsActive { get; set; } = true;

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }
}
