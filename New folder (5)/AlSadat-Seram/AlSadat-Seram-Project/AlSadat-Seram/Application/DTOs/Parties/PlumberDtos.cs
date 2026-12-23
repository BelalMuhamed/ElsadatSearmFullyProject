using Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Parties;

/// <summary>The plumbers list filters (contract M5 §2.3).</summary>
public sealed class PlumberListQuery : PartyListQuery
{
    public bool? HasAccount { get; set; }

    public bool? IsActive { get; set; }

    /// <summary>The filters alone, shared with the export.</summary>
    public PlumberFilters Filters() => new(Search, GovernorateId, CityId, HasAccount, IsActive);
}

/// <summary>The plumbers list as Excel or PDF.</summary>
public sealed class PlumberExportQuery : PartyExportQuery
{
    public bool? HasAccount { get; set; }

    public bool? IsActive { get; set; }

    /// <inheritdoc cref="PlumberListQuery.Filters" />
    public PlumberFilters Filters() => new(Search, GovernorateId, CityId, HasAccount, IsActive);
}

/// <summary>What the list and its export filter by.</summary>
public sealed record PlumberFilters(string? Search, int? GovernorateId, int? CityId, bool? HasAccount, bool? IsActive);

/// <summary>A row of the plumbers list.</summary>
public sealed record PlumberListItemDto(
    int Id, string Name, string Phone, string? Specialty, string? CityName, int Points, bool HasAccount, bool IsActive);

/// <summary>The plumber's file (screen 46, its basic part).</summary>
/// <param name="CanCreateAccount">Whether «اعمله حساب» would work now.</param>
/// <param name="CreateAccountBlockedReason">Why not, in the reader's language.</param>
public sealed record PlumberDetailsDto(
    int Id,
    string Name,
    string Phone,
    int? GovernorateId,
    string? GovernorateName,
    int? CityId,
    string? CityName,
    string? Address,
    string? Specialty,
    string? LicenseNumber,
    int Points,
    bool HasAccount,
    bool CanCreateAccount,
    string? CreateAccountBlockedReason,
    bool IsActive,
    DateTime CreatedAt,
    string? CreatedBy);

/// <summary>Add or edit a plumber (contract M5 §2.3); the name and phone are enough.</summary>
public sealed class SavePlumberRequest
{
    /// <summary>Longest phone as typed, before it is cleaned.</summary>
    public const int PhoneMaxLength = 30;

    [Required(ErrorMessage = "Common.Required")]
    [StringLength(Plumber.NameMaxLength, ErrorMessage = "Common.TooLong")]
    public string Name { get; set; } = string.Empty;

    /// <summary>A mobile, written in any common way.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [StringLength(PhoneMaxLength, ErrorMessage = "Common.TooLong")]
    public string Phone { get; set; } = string.Empty;

    public int? CityId { get; set; }

    [StringLength(Plumber.AddressMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Address { get; set; }

    [StringLength(Plumber.SpecialtyMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Specialty { get; set; }

    [StringLength(Plumber.LicenseNumberMaxLength, ErrorMessage = "Common.TooLong")]
    public string? LicenseNumber { get; set; }
}

/// <summary>Deactivates a plumber. The reason is required when they have a login, which closes too.</summary>
public sealed class DeactivatePlumberRequest
{
    /// <summary>Longest reason, as for any user.</summary>
    public const int ReasonMaxLength = 500;

    [StringLength(ReasonMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Reason { get; set; }
}

/// <summary>Body of <c>POST /api/plumbers/accounts</c>: «اعملهم حسابات» for the picked plumbers (D163).</summary>
public sealed class CreatePlumberAccountsRequest
{
    /// <summary>Most plumbers one request takes; hashing their first passwords is slow on purpose.</summary>
    public const int MaxPlumbers = 500;

    [Required(ErrorMessage = "Common.Required")]
    [MinLength(1, ErrorMessage = "Common.Required")]
    [MaxLength(MaxPlumbers, ErrorMessage = "Plumber.TooManyAccounts")]
    public List<int> Ids { get; set; } = [];
}

/// <summary>What happened to one picked plumber.</summary>
/// <param name="Name">Null when there is no such plumber.</param>
/// <param name="Succeeded">They have a login now, made by this request.</param>
/// <param name="Code">The error code when it wasn't made (D22).</param>
/// <param name="Message">Why, in the reader's language.</param>
public sealed record PlumberAccountResultDto(int Id, string? Name, bool Succeeded, string? Code, string? Message);

/// <summary>The plumber who already has a phone number.</summary>
public sealed record PlumberPhoneOwnerDto(string Name, int PlumberId);

/// <summary>The keys of the plumbers export columns.</summary>
public static class PlumberExportColumns
{
    public const string Name = "name";
    public const string Phone = "phone";
    public const string Specialty = "specialty";
    public const string LicenseNumber = "licenseNumber";
    public const string Governorate = "governorate";
    public const string City = "city";
    public const string Address = "address";
    public const string Points = "points";
    public const string HasAccount = "hasAccount";
    public const string IsActive = "isActive";

    /// <summary>Every column, in the table's order.</summary>
    public static readonly IReadOnlyList<string> All =
        [Name, Phone, Specialty, LicenseNumber, Governorate, City, Address, Points, HasAccount, IsActive];
}
