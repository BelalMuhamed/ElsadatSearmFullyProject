using Application.CommonPagination;
using Application.DTOs.Export;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.DTOs.Users;

/// <summary>The filters of screen 10 (contract M1 §2.3), shared by the list and its export.</summary>
/// <param name="Type">The tab; null = «الكل».</param>
/// <param name="Search">Part of the name, phone or username.</param>
/// <param name="CategoryId">Only users on this category.</param>
/// <param name="Status">Active or suspended; users deleted by the old screens count as suspended (D77).</param>
public sealed record UserFilters(UserType? Type, string? Search, int? CategoryId, UserStatus? Status);

/// <summary><c>GET /api/users</c>: the filters and the page.</summary>
public sealed class UserListQuery : PageRequest
{
    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;

    public UserType? type { get; set; }

    [StringLength(SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? search { get; set; }

    public int? categoryId { get; set; }

    public UserStatus? status { get; set; }

    /// <summary>The filters alone.</summary>
    public UserFilters Filters() => new(type, search, categoryId, status);
}

/// <summary>
/// <c>GET /api/users/export</c> (D59): the list's filters + the file type, the columns, and either the
/// picked rows (<c>ids</c>) or one page (<c>page</c>/<c>pageSize</c>); neither = every row with the filters.
/// </summary>
public sealed class UserExportQuery
{
    public UserType? type { get; set; }

    [StringLength(UserListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? search { get; set; }

    public int? categoryId { get; set; }

    public UserStatus? status { get; set; }

    public ExportFormat format { get; set; } = ExportFormat.Excel;

    /// <summary>Column keys separated by commas, in the table's order (<see cref="UserExportColumns"/>); empty = all.</summary>
    public string? columns { get; set; }

    /// <summary>Picked user ids separated by commas.</summary>
    public string? ids { get; set; }

    /// <summary>With <see cref="pageSize"/>: export that page only (clamped like <see cref="PageRequest"/>).</summary>
    public int? page { get; set; }

    public int? pageSize { get; set; }

    /// <summary>The filters alone.</summary>
    public UserFilters Filters() => new(type, search, categoryId, status);
}

/// <summary>The keys of the exportable columns of screen 10 (the table's column keys).</summary>
public static class UserExportColumns
{
    public const string FullName = "fullName";
    public const string Login = "login";
    public const string UserType = "userType";
    public const string Category = "category";
    public const string Status = "status";
    public const string LastLoginAt = "lastLoginAt";

    /// <summary>Every column, in the screen's order.</summary>
    public static IReadOnlyList<string> All { get; } = [FullName, Login, UserType, Category, Status, LastLoginAt];
}

/// <summary>One row of screen 10.</summary>
/// <param name="login">Username for an employee, phone for the rest (as the screen shows it).</param>
/// <param name="overrideCount">How many exceptions to the category («+2 استثناء»).</param>
/// <param name="suspendedReason">Why it is suspended; for a user deleted by the old screens a fixed text (D77).</param>
/// <param name="deleted">Deleted by the old employee/representative screens: shown suspended, can't be reactivated here (D77).</param>
/// <param name="lastLoginAt">UTC.</param>
/// <param name="pendingPasswordReset">A «نسيت كلمة السر» request is waiting.</param>
public sealed record UserListItemDto(
    string id,
    string fullName,
    string? login,
    [property: JsonConverter(typeof(JsonStringEnumConverter<UserType>))] UserType userType,
    bool isSuperAdmin,
    UserListCategoryDto? category,
    int overrideCount,
    [property: JsonConverter(typeof(JsonStringEnumConverter<UserStatus>))] UserStatus status,
    string? suspendedReason,
    bool deleted,
    DateTime? lastLoginAt,
    [property: JsonConverter(typeof(JsonStringEnumConverter<LoginClient>))] LoginClient? lastLoginClient,
    bool pendingPasswordReset);

/// <summary>The user's category, named in the request's language.</summary>
public sealed record UserListCategoryDto(int id, string name);

/// <summary>
/// The page (same fields as <see cref="PagedResult{T}"/>) + <c>typeCounts</c> for the tabs: counted with
/// every filter but the type; keys <c>all</c>, <c>Employee</c>, <c>Representative</c>, <c>Customer</c>, <c>Plumber</c>.
/// </summary>
public sealed class UserListResult(PagedResult<UserListItemDto> page, IReadOnlyDictionary<string, int> typeCounts)
{
    public IReadOnlyList<UserListItemDto> Items { get; } = page.Items;
    public int Page { get; } = page.Page;
    public int PageSize { get; } = page.PageSize;
    public int TotalCount { get; } = page.TotalCount;
    public int TotalPages { get; } = page.TotalPages;
    public IReadOnlyDictionary<string, int> TypeCounts { get; } = typeCounts;
}
