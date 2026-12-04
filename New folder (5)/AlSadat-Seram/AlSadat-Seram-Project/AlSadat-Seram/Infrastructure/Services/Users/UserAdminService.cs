using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Audit;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.Users;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Export;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Entities.Auth;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Users;

/// <inheritdoc cref="IUserAdminService" />
public sealed class UserAdminService(
    AppDbContext context,
    ILocalizationService localization,
    IExportService export,
    ICurrentUserService currentUser,
    IAuditTrail auditTrail,
    UserManager<ApplicationUser> userManager,
    TimeProvider clock) : IUserAdminService
{
    /// <summary>The <c>typeCounts</c> key of the «الكل» tab.</summary>
    private const string AllTypes = "all";

    private const string UserNotFound = "User.NotFound";
    private const string SuperAdminOnly = "User.SuperAdminOnly";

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

    /// <inheritdoc />
    public async Task<Result<UserListItemDto>> SuspendAsync(string userId, SuspendUserRequest request, CancellationToken cancellationToken = default)
    {
        if (request.reason?.Trim() is not { Length: > 0 } reason)
            return Result<UserListItemDto>.FailureKey("User.SuspendReasonRequired", HttpStatusCode.BadRequest);
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Result<UserListItemDto>.FailureKey(UserNotFound, HttpStatusCode.NotFound);
        var callerId = currentUser.RequireUserId();
        if (user.Id == callerId)
            return Result<UserListItemDto>.FailureKey("User.CannotSuspendSelf", HttpStatusCode.BadRequest);
        if (user.IsSuperAdmin && !currentUser.IsSuperAdmin)
            return Result<UserListItemDto>.FailureKey("User.CannotSuspendSuperAdmin", HttpStatusCode.Forbidden);
        if (user.IsDeleted || user.Status == UserStatus.Suspended)
            return Result<UserListItemDto>.FailureKey("User.AlreadySuspended", HttpStatusCode.Conflict);

        user.Status = UserStatus.Suspended;
        user.SuspendedReason = reason;
        user.SuspendedAt = Now;
        user.SuspendedBy = callerId;
        var revoked = await EndSessionsAsync(user, RevokedReason.UserDeactivated, cancellationToken);
        LogAuthEvent(AuthEventType.UserDeactivated, user.Id, callerId, $"{revoked} active session(s) revoked");
        await context.SaveChangesAsync(cancellationToken);

        return Result<UserListItemDto>.SuccessKey("User.Suspended", await ReadAsync(user.Id, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<Result<UserListItemDto>> ReactivateAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Result<UserListItemDto>.FailureKey(UserNotFound, HttpStatusCode.NotFound);
        if (user.IsSuperAdmin && !currentUser.IsSuperAdmin)
            return Result<UserListItemDto>.FailureKey(SuperAdminOnly, HttpStatusCode.Forbidden);
        if (user.IsDeleted)
            return Result<UserListItemDto>.FailureKey("User.DeletedInModule", HttpStatusCode.Conflict);
        if (user.Status != UserStatus.Suspended)
            return Result<UserListItemDto>.FailureKey("User.NotSuspended", HttpStatusCode.Conflict);

        user.Status = UserStatus.Active;
        user.SuspendedReason = null;
        user.SuspendedAt = null;
        user.SuspendedBy = null;
        LogAuthEvent(AuthEventType.UserReactivated, user.Id, currentUser.RequireUserId(), detail: null);
        await context.SaveChangesAsync(cancellationToken);

        return Result<UserListItemDto>.SuccessKey("User.Reactivated", await ReadAsync(user.Id, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<Result<UserListItemDto>> RevokeSessionsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Result<UserListItemDto>.FailureKey(UserNotFound, HttpStatusCode.NotFound);
        if (user.IsSuperAdmin && !currentUser.IsSuperAdmin)
            return Result<UserListItemDto>.FailureKey(SuperAdminOnly, HttpStatusCode.Forbidden);

        var revoked = await EndSessionsAsync(user, RevokedReason.AdminRevoked, cancellationToken);
        LogAuthEvent(AuthEventType.AdminRevokedSessions, user.Id, currentUser.RequireUserId(), $"{revoked} active session(s) revoked");
        auditTrail.Record(new AuditEvent(AuditAreas.Users, "Audit.SessionsRevoked", nameof(ApplicationUser), user.Id, user.FullName));
        await context.SaveChangesAsync(cancellationToken);

        return Result<UserListItemDto>.SuccessKey("User.SessionsRevoked", await ReadAsync(user.Id, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<Result<TemporaryPasswordDto>> CreateTemporaryPasswordAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return Result<TemporaryPasswordDto>.FailureKey(UserNotFound, HttpStatusCode.NotFound);
        var callerId = currentUser.RequireUserId();
        if (user.Id == callerId)
            return Result<TemporaryPasswordDto>.FailureKey("User.CannotEditSelf", HttpStatusCode.BadRequest);
        if (user.IsSuperAdmin && !currentUser.IsSuperAdmin)
            return Result<TemporaryPasswordDto>.FailureKey(SuperAdminOnly, HttpStatusCode.Forbidden);
        if (user.IsDeleted)
            return Result<TemporaryPasswordDto>.FailureKey("User.DeletedInModule", HttpStatusCode.Conflict);

        var password = TemporaryPassword.Generate();
        foreach (var validator in userManager.PasswordValidators)
        {
            // The shape always passes the rules; a failure means the rules changed and the shape must follow.
            if (!(await validator.ValidateAsync(userManager, user, password)).Succeeded)
                throw new InvalidOperationException("The temporary password shape no longer passes the password rules.");
        }
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
        user.MustChangePassword = true;
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        await EndSessionsAsync(user, RevokedReason.PasswordChanged, cancellationToken);

        var payload = PasswordResetPayload.Write(user.Id);
        var pending = await context.ApprovalRequests
            .Where(r => r.Type == ApprovalType.PasswordReset && r.Status == ApprovalStatus.Pending && r.Payload == payload)
            .ToListAsync(cancellationToken);
        foreach (var request in pending)
        {
            request.Status = ApprovalStatus.Approved;
            request.DecidedBy = callerId;
            request.DecidedAt = Now;
        }

        LogAuthEvent(AuthEventType.TemporaryPasswordCreated, user.Id, callerId, detail: null);
        auditTrail.Record(new AuditEvent(
            AuditAreas.Users, "Audit.TemporaryPasswordCreated", nameof(ApplicationUser), user.Id, user.FullName,
            Note: pending.Count > 0 ? string.Join(" ", pending.Select(r => $"#{r.Id}")) : null));
        await context.SaveChangesAsync(cancellationToken);

        return Result<TemporaryPasswordDto>.SuccessKey("User.TemporaryPasswordCreated", new TemporaryPasswordDto(password));
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Revokes the user's live refresh tokens and gives them a new security stamp (saved by the caller,
    /// in the same save): a token this query missed still fails the stamp check, and every access token
    /// stops at its next request (D3, D76). The save also evicts their cached access.
    /// </summary>
    /// <returns>How many sessions were live.</returns>
    private async Task<int> EndSessionsAsync(ApplicationUser user, RevokedReason reason, CancellationToken cancellationToken)
    {
        var tokens = await context.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.RevokedAt = Now;
            token.RevokedByIp = currentUser.IpAddress;
            token.RevokedReason = reason;
        }
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        return tokens.Count;
    }

    private void LogAuthEvent(AuthEventType type, string userId, string actorId, string? detail) =>
        context.AuthAuditLogs.Add(new AuthAuditLog
        {
            EventType = type,
            UserId = userId,
            ActorUserId = actorId,
            Succeeded = true,
            IpAddress = currentUser.IpAddress ?? "unknown",
            Detail = detail,
            OccurredAt = Now
        });

    /// <summary>The user's row of screen 10 after a change.</summary>
    private async Task<UserListItemDto> ReadAsync(string userId, CancellationToken cancellationToken) =>
        ToDto(await Rows(context.Users.AsNoTracking().Where(u => u.Id == userId)).FirstAsync(cancellationToken));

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
