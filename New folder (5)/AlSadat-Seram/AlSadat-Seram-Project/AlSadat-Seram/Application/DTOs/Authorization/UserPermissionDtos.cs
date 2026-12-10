using Application.Common;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.Authorization;

/// <summary>Screen 11 (contract M1 §2.3): whose permissions, from where, and what the caller may change.</summary>
/// <param name="rowVersion">The user's version; send it back on save (two edits at once → 409).</param>
/// <param name="cells">Only the permissions the user has or had through the category; the rest are «no».</param>
/// <param name="editable">The cells the caller may change (D65).</param>
/// <param name="pendingPasswordReset">A «نسيت كلمة السر» request waiting for a temporary password; null when none.</param>
public sealed record UserPermissionsDto(
    PermissionUserDto user,
    UserCategoryDto? category,
    UserPermissionSummaryDto summary,
    IReadOnlyList<UserPermissionCellDto> cells,
    IReadOnlyList<int> editable,
    string rowVersion,
    PendingPasswordResetDto? pendingPasswordReset);

/// <summary>«طلب استرجاع من محمد من ساعة» on screen 11.</summary>
/// <param name="requestedAt">UTC.</param>
public sealed record PendingPasswordResetDto(int requestId, DateTime requestedAt);

/// <summary>The user at the top of screen 11; <c>login</c> = username for an employee, phone for the rest.</summary>
/// <param name="department">The employee's department; null for other user types.</param>
public sealed record PermissionUserDto(
    string id,
    string fullName,
    [property: JsonConverter(typeof(JsonStringEnumConverter<UserType>))] UserType userType,
    string? login,
    bool isSuperAdmin,
    string? department);

/// <summary>The user's category with how many cells it holds.</summary>
public sealed record UserCategoryDto(int id, string name, int permissionCount);

/// <summary>«34 من الفئة · +2 · −1 · 35».</summary>
public sealed record UserPermissionSummaryDto(int fromCategory, int granted, int revoked, int total);

/// <summary>One cell and where it comes from.</summary>
public sealed record UserPermissionCellDto(
    int permissionId,
    [property: JsonConverter(typeof(JsonStringEnumConverter<PermissionSource>))] PermissionSource source);

/// <summary>Replaces all of the user's exceptions; both lists empty = back to the category.</summary>
public sealed class UpdateUserPermissionsRequest
{
    [Required(ErrorMessage = "Common.Required")]
    public List<int> grants { get; set; } = [];

    [Required(ErrorMessage = "Common.Required")]
    public List<int> revokes { get; set; } = [];

    [Required(ErrorMessage = "Common.Required")]
    public string rowVersion { get; set; } = string.Empty;
}

/// <summary>Moves the user to another category; a missing id is 400 <c>User.CategoryRequired</c>.</summary>
public sealed class ChangeUserCategoryRequest
{
    public int? categoryId { get; set; }
}

/// <summary>A line of the user's permission history: who, when, and what changed.</summary>
/// <param name="text">The event in the request's language, e.g. «غيّر صلاحيات المستخدم».</param>
/// <param name="changes">Field → old/new: <c>Category</c> (names), <c>Granted</c>, <c>Revoked</c> (codes).</param>
/// <param name="note">The permission request it came from, e.g. <c>#88</c>, when it did.</param>
public sealed record UserPermissionHistoryItemDto(
    long id, DateTime at, string? by, string text, IReadOnlyList<HistoryChangeDto> changes, string? note);

/// <summary>One field's value before and after.</summary>
public sealed record HistoryChangeDto(string field, string? old, string? @new);
