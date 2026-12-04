using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Users;
using Application.Services.contract.Export;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Users;

/// <inheritdoc cref="IUserAdminService" />
public sealed class UserAdminService(
    AppDbContext context,
    ILocalizationService localization,
    IExportService export) : IUserAdminService
{
    /// <summary>The <c>typeCounts</c> key of the «الكل» tab.</summary>
    private const string AllTypes = "all";

    /// <inheritdoc />
    public async Task<Result<UserListResult>> ListAsync(UserListQuery query, CancellationToken cancellationToken = default)
    {
        var filters = query.Filters();
        var users = Filtered(filters, withType: true);
        var totalCount = await users.CountAsync(cancellationToken);
        var rows = await Rows(users)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var byType = await Filtered(filters, withType: false)
            .GroupBy(u => u.UserType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Type, g => g.Count, cancellationToken);
        var typeCounts = new Dictionary<string, int> { [AllTypes] = byType.Values.Sum() };
        foreach (var type in Enum.GetValues<UserType>())
            typeCounts[type.ToString()] = byType.GetValueOrDefault(type);

        var page = new PagedResult<UserListItemDto>(rows.Select(ToDto).ToList(), totalCount, query.Page, query.PageSize);
        return Result<UserListResult>.Success(new UserListResult(page, typeCounts), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportAsync(UserExportQuery query, CancellationToken cancellationToken = default)
    {
        var keys = (query.columns ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (keys.Count == 0)
            keys = [.. UserExportColumns.All];
        if (keys.FirstOrDefault(k => !UserExportColumns.All.Contains(k)) is { } unknown)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);

        var filters = query.Filters();
        var users = Filtered(filters, withType: true);
        var ids = (query.ids ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var rowsQuery = Rows(ids.Length > 0 ? users.Where(u => ids.Contains(u.Id)) : users);
        if (ids.Length == 0 && query.page is { } pageNumber && query.pageSize is { } size)
        {
            var paging = new PageRequest { Page = pageNumber, PageSize = size };
            rowsQuery = rowsQuery.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize);
        }
        // One row past the limit is enough for the export service to refuse (D45).
        var rows = (await rowsQuery.Take(ExportLimits.MaxRows + 1).ToListAsync(cancellationToken))
            .Select(ToDto)
            .ToList();

        var table = new ExportTable(
            localization.Resolve("Users.Title"),
            "users",
            keys.Select(Column).ToList(),
            rows.Select(row => (IReadOnlyList<object?>)keys.Select(key => Cell(row, key)).ToList()).ToList(),
            await ExportFiltersAsync(filters, cancellationToken));
        return await export.ExportAsync(table, query.format, cancellationToken);
    }

    /// <summary>
    /// The users matching the filters. A user deleted by the old employee/representative screens counts
    /// as suspended (D77, contract §1.1).
    /// </summary>
    private IQueryable<ApplicationUser> Filtered(UserFilters filters, bool withType)
    {
        var users = context.Users.AsNoTracking();
        if (withType && filters.Type is { } type)
            users = users.Where(u => u.UserType == type);
        if (filters.Search?.Trim() is { Length: > 0 } search)
            users = users.Where(u => u.FullName.Contains(search)
                                     || (u.PhoneNumber != null && u.PhoneNumber.Contains(search))
                                     || (u.UserName != null && u.UserName.Contains(search)));
        if (filters.CategoryId is { } categoryId)
            users = users.Where(u => u.PermissionCategoryId == categoryId);
        users = filters.Status switch
        {
            UserStatus.Active => users.Where(u => !u.IsDeleted && u.Status == UserStatus.Active),
            UserStatus.Suspended => users.Where(u => u.IsDeleted || u.Status == UserStatus.Suspended),
            _ => users
        };
        return users;
    }

    /// <summary>One query for the page: the counts are subqueries, no N+1.</summary>
    private IQueryable<UserRow> Rows(IQueryable<ApplicationUser> users) =>
        users
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .Select(u => new UserRow(
                u.Id,
                u.FullName,
                u.UserName,
                u.PhoneNumber,
                u.UserType,
                u.IsSuperAdmin,
                u.PermissionCategoryId,
                u.PermissionCategory == null ? null : u.PermissionCategory.NameAr,
                u.PermissionCategory == null ? null : u.PermissionCategory.NameEn,
                context.UserPermissionOverrides.Count(o => o.UserId == u.Id),
                u.Status,
                u.SuspendedReason,
                u.IsDeleted,
                u.LastLoginAt,
                u.LastLoginClient,
                context.ApprovalRequests.Any(r => r.Type == ApprovalType.PasswordReset
                                                  && r.Status == ApprovalStatus.Pending
                                                  && r.Payload == PasswordResetPayload.Prefix + u.Id + PasswordResetPayload.Suffix)));

    private UserListItemDto ToDto(UserRow row)
    {
        var category = row.CategoryId is { } categoryId
            ? new UserListCategoryDto(categoryId, LocalizedNames.Pick(row.CategoryNameAr!, row.CategoryNameEn, localization.CurrentLanguage))
            : null;
        return new UserListItemDto(
            row.Id,
            row.FullName,
            row.UserType == UserType.Employee ? row.UserName : row.PhoneNumber,
            row.UserType,
            row.IsSuperAdmin,
            category,
            row.OverrideCount,
            row.IsDeleted ? UserStatus.Suspended : row.Status,
            row.IsDeleted ? localization.Resolve("User.DeletedReason") : row.SuspendedReason,
            row.IsDeleted,
            row.LastLoginAt is { } at ? DateTime.SpecifyKind(at, DateTimeKind.Utc) : null,
            row.LastLoginClient,
            row.PendingPasswordReset);
    }

    /// <summary>The header is <c>Users.Column.{key}</c> in the request's language.</summary>
    private ExportColumn Column(string key) => new(
        localization.Resolve($"Users.Column.{key}"),
        key == UserExportColumns.LastLoginAt ? ExportColumnKind.DateTime : ExportColumnKind.Text);

    private object? Cell(UserListItemDto row, string key) => key switch
    {
        UserExportColumns.FullName => row.fullName,
        UserExportColumns.Login => row.login,
        UserExportColumns.UserType => localization.Resolve($"UserType.{row.userType}"),
        UserExportColumns.Category => row.isSuperAdmin ? localization.Resolve("User.SuperAdmin") : row.category?.name,
        UserExportColumns.Status => localization.Resolve($"UserStatus.{row.status}"),
        UserExportColumns.LastLoginAt => row.lastLoginAt,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown export column.")
    };

    /// <summary>The filters printed above the table.</summary>
    private async Task<IReadOnlyList<ExportFilter>> ExportFiltersAsync(UserFilters filters, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (filters.Type is { } type)
            list.Add(new ExportFilter(localization.Resolve("Users.Column.userType"), localization.Resolve($"UserType.{type}")));
        if (filters.Search?.Trim() is { Length: > 0 } search)
            list.Add(new ExportFilter(localization.Resolve("Users.Filter.Search"), search));
        if (filters.CategoryId is { } categoryId)
        {
            var name = await context.PermissionCategories
                .Where(c => c.Id == categoryId)
                .Select(c => new { c.NameAr, c.NameEn })
                .FirstOrDefaultAsync(cancellationToken);
            list.Add(new ExportFilter(
                localization.Resolve("Users.Column.category"),
                name is null ? $"#{categoryId}" : LocalizedNames.Pick(name.NameAr, name.NameEn, localization.CurrentLanguage)));
        }
        if (filters.Status is { } status)
            list.Add(new ExportFilter(localization.Resolve("Users.Column.status"), localization.Resolve($"UserStatus.{status}")));
        return list;
    }

    /// <summary>What the list reads per user, before the names are picked for the request's language.</summary>
    private sealed record UserRow(
        string Id,
        string FullName,
        string? UserName,
        string? PhoneNumber,
        UserType UserType,
        bool IsSuperAdmin,
        int? CategoryId,
        string? CategoryNameAr,
        string? CategoryNameEn,
        int OverrideCount,
        UserStatus Status,
        string? SuspendedReason,
        bool IsDeleted,
        DateTime? LastLoginAt,
        LoginClient? LastLoginClient,
        bool PendingPasswordReset);
}
