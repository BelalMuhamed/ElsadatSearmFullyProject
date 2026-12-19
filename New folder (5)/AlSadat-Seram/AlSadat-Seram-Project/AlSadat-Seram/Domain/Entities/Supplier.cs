using Domain.Common;
using Domain.Entities.Commonitems;

namespace Domain.Entities;

/// <summary>A supplier (contract M5 §1.3): no login and no wallet. The balance comes from the posted lines of <see cref="AccountId"/>.</summary>
[Audited(AuditAreas.Suppliers, ReferenceProperty = nameof(Name), Only =
    [nameof(Name), nameof(Phone), nameof(CityId), nameof(Address), nameof(IsActive)])]
public class Supplier : BaseEntity, IAuditedEntity
{
    /// <summary>Longest name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Longest phone number.</summary>
    public const int PhoneMaxLength = 20;

    /// <summary>Longest address.</summary>
    public const int AddressMaxLength = 500;

    public string Name { get; set; } = string.Empty;

    /// <summary>A mobile or a landline with its area code, normalized; unique among suppliers (D158).</summary>
    public string Phone { get; set; } = string.Empty;

    public int? CityId { get; set; }
    public City? City { get; set; }

    public string? Address { get; set; }

    /// <summary>False = not offered for a new purchase; the statement and paying them keep working.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>The supplier's own account under «الموردين».</summary>
    public int AccountId { get; set; }

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }
}
