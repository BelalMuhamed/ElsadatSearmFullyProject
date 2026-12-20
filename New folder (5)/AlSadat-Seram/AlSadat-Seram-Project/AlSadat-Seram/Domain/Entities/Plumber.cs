using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Entities.Loyalty;
using Domain.Entities.Users;

namespace Domain.Entities;

/// <summary>
/// A plumber (contract M5 §1.4): points and coupons, no chart account. This row is the original; a plumber
/// may also have a login (<see cref="UserId"/>), and then the name, phone, city, address and status are kept
/// equal on both by <c>PlumberAccountSync</c>. Not <see cref="AuditedAttribute"/>: the service logs the events.
/// </summary>
public class Plumber : BaseEntity, IAuditedEntity
{
    /// <summary>Longest name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Longest phone number.</summary>
    public const int PhoneMaxLength = 20;

    /// <summary>Longest address.</summary>
    public const int AddressMaxLength = 500;

    /// <summary>Longest specialty.</summary>
    public const int SpecialtyMaxLength = 100;

    /// <summary>Longest licence number.</summary>
    public const int LicenseNumberMaxLength = 50;

    public string Name { get; set; } = string.Empty;

    /// <summary>A mobile, normalized; unique among plumbers.</summary>
    public string Phone { get; set; } = string.Empty;

    public int? CityId { get; set; }
    public City? City { get; set; }

    public string? Address { get; set; }

    /// <summary>Free text («سباكة منزلية»).</summary>
    public string? Specialty { get; set; }

    /// <summary>Unique when filled in.</summary>
    public string? LicenseNumber { get; set; }

    /// <summary>The plumber's login; null = «من غير حساب».</summary>
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    /// <summary>False = not offered for a new inspection, and their login is suspended if they have one.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Their points; created with the plumber, login or not.</summary>
    public LoyaltyWallet Wallet { get; set; } = null!;

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }
}
