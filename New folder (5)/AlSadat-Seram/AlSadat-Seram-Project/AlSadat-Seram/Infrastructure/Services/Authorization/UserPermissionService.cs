using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Audit;
using Application.DTOs.Authorization;
using Application.DTOs.Notifications;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.Authorization;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Notifications;
using Domain.Common;
using Domain.Entities.Authorization;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Data.Interceptors;
using Infrastructure.Services.Users;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;

namespace Infrastructure.Services.Authorization;

/// <inheritdoc cref="IUserPermissionService" />
public sealed class UserPermissionService(
    AppDbContext context,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    IAuditTrail auditTrail,
    INotificationPublisher notifications) : IUserPermissionService
{
    private const string UserNotFound = "User.NotFound";
    private const string PermissionsChangedEvent = "Audit.UserPermissionsChanged";
    private const string CategoryChangedEvent = "Audit.UserCategoryChanged";

    /// <inheritdoc />
    public async Task<Result<UserPermissionsDto>> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var dto = await ReadAsync(userId, await CallerAsync(cancellationToken), cancellationToken);
        return dto is null
            ? Result<UserPermissionsDto>.FailureKey(UserNotFound, HttpStatusCode.NotFound)
            : Result<UserPermissionsDto>.Success(dto, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<UserPermissionsDto>> UpdateAsync(string userId, UpdateUserPermissionsRequest request, CancellationToken cancellationToken = default)
    {
        var user = await LiveUserAsync(userId, cancellationToken);
        if (user is null)
            return Result<UserPermissionsDto>.FailureKey(UserNotFound, HttpStatusCode.NotFound);
        var caller = await CallerAsync(cancellationToken);
        if (EditRefusal(caller, user) is { } refusal)
            return refusal;
        if (request.rowVersion != user.ConcurrencyStamp)
            return Result<UserPermissionsDto>.FailureKey(ErrorCodes.ConcurrencyConflict, HttpStatusCode.Conflict);

        var catalog = await CatalogAsync(cancellationToken);
        if (request.grants.Concat(request.revokes).Any(id => !catalog.ContainsKey(id)))
            return Result<UserPermissionsDto>.FailureKey("Permission.Unknown", HttpStatusCode.BadRequest);
        if (request.revokes.Any(id => catalog[id].IsBaseline))
            return Result<UserPermissionsDto>.FailureKey("Permission.BaselineCannotBeRevoked", HttpStatusCode.BadRequest);

        var category = await CategoryIdsAsync(user.PermissionCategoryId, cancellationToken);
        var (grants, revokes) = EffectivePermissionRules.Normalize(category, Baseline(catalog), request.grants, request.revokes);
        var wanted = grants.ToDictionary(id => id, _ => PermissionOverrideKind.Grant);
        foreach (var id in revokes)
            wanted[id] = PermissionOverrideKind.Revoke;

        var rows = await context.UserPermissionOverrides.Where(o => o.UserId == userId).ToListAsync(cancellationToken);
        var changed = rows.Select(r => r.PermissionId).Concat(wanted.Keys).Distinct()
            .Where(id => rows.FirstOrDefault(r => r.PermissionId == id)?.Kind != wanted.GetValueOrDefault(id))
            .ToList();
        if (!CallerPermissions.HoldsAll(caller.Held, changed))
            return Result<UserPermissionsDto>.FailureKey("Permission.CannotGrantUnheld", HttpStatusCode.Forbidden);

        if (changed.Count > 0)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var before = Describe(rows.Select(r => (r.PermissionId, r.Kind)), catalog);
            ApplyOverrides(user.Id, rows, wanted, caller.UserId);
            var changes = Diff(before, Describe(wanted.Select(w => (w.Key, w.Value)), catalog));
            await SaveChangeAsync(user, request.rowVersion, PermissionsChangedEvent, changes, caller, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        var dto = await ReadAsync(userId, caller, cancellationToken);
        return Result<UserPermissionsDto>.SuccessKey("Permission.Saved", dto!);
    }

    /// <inheritdoc />
    public async Task<Result<UserPermissionsDto>> ChangeCategoryAsync(string userId, ChangeUserCategoryRequest request, CancellationToken cancellationToken = default)
    {
        if (request.categoryId is not { } categoryId)
            return Result<UserPermissionsDto>.FailureKey("User.CategoryRequired", HttpStatusCode.BadRequest);
        var user = await LiveUserAsync(userId, cancellationToken);
        if (user is null)
            return Result<UserPermissionsDto>.FailureKey(UserNotFound, HttpStatusCode.NotFound);
        var caller = await CallerAsync(cancellationToken);
        if (EditRefusal(caller, user) is { } refusal)
            return refusal;

        var names = await context.PermissionCategories
            .Where(c => c.Id == categoryId || c.Id == user.PermissionCategoryId)
            .Select(c => new { c.Id, c.NameAr })
            .ToDictionaryAsync(c => c.Id, c => c.NameAr, cancellationToken);
        if (!names.ContainsKey(categoryId))
            return Result<UserPermissionsDto>.FailureKey("Category.NotFound", HttpStatusCode.NotFound);
        var category = await CategoryIdsAsync(categoryId, cancellationToken);
        if (!CallerPermissions.HoldsAll(caller.Held, category))
            return Result<UserPermissionsDto>.FailureKey("Permission.CannotGrantUnheld", HttpStatusCode.Forbidden);

        if (user.PermissionCategoryId != categoryId)
        {
            var catalog = await CatalogAsync(cancellationToken);
            var rows = await context.UserPermissionOverrides.Where(o => o.UserId == userId).ToListAsync(cancellationToken);
            var (grants, revokes) = EffectivePermissionRules.Normalize(
                category, Baseline(catalog),
                rows.Where(r => r.Kind == PermissionOverrideKind.Grant).Select(r => r.PermissionId),
                rows.Where(r => r.Kind == PermissionOverrideKind.Revoke).Select(r => r.PermissionId));

            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            var before = Describe(rows.Select(r => (r.PermissionId, r.Kind)), catalog);
            // Exceptions that no longer change anything on the new category are dropped (contract §2.3).
            var useless = rows.Where(r => !grants.Contains(r.PermissionId) && !revokes.Contains(r.PermissionId)).ToList();
            context.UserPermissionOverrides.RemoveRange(useless);
            var changes = new List<AuditFieldChange>
            {
                new("Category", user.PermissionCategoryId is { } old ? names.GetValueOrDefault(old) : null, names[categoryId])
            };
            changes.AddRange(Diff(before, Describe(rows.Except(useless).Select(r => (r.PermissionId, r.Kind)), catalog)));
            user.PermissionCategoryId = categoryId;
            await SaveChangeAsync(user, user.ConcurrencyStamp, CategoryChangedEvent, changes, caller, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        var dto = await ReadAsync(userId, caller, cancellationToken);
        return Result<UserPermissionsDto>.SuccessKey("User.CategoryChanged", dto!);
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<UserPermissionHistoryItemDto>>> HistoryAsync(string userId, PageRequest page, CancellationToken cancellationToken = default)
    {
        if (!await context.Users.AnyAsync(u => u.Id == userId, cancellationToken))
            return Result<PagedResult<UserPermissionHistoryItemDto>>.FailureKey(UserNotFound, HttpStatusCode.NotFound);

        var rows = await context.AuditEntries
            .AsNoTracking()
            .Where(a => a.Area == AuditAreas.UserPermissions
                        && a.EntityType == nameof(ApplicationUser)
                        && a.EntityId == userId
                        && a.EventKey != null)
            .OrderByDescending(a => a.Id)
            .Select(a => new { a.Id, a.OccurredAt, a.UserName, a.EventKey, a.Changes, a.Note })
            .ToPagedResultAsync(page, cancellationToken);

        var items = rows.Items
            .Select(a => new UserPermissionHistoryItemDto(
                a.Id, DateTime.SpecifyKind(a.OccurredAt, DateTimeKind.Utc), a.UserName, localization.Resolve(a.EventKey!),
                ReadChanges(a.Changes), a.Note))
            .ToList();
        return Result<PagedResult<UserPermissionHistoryItemDto>>.Success(
            new PagedResult<UserPermissionHistoryItemDto>(items, rows.TotalCount, rows.Page, rows.PageSize), HttpStatusCode.OK);
    }

    /// <summary>Who is asking and what they may hand out.</summary>
    private sealed record Caller(string UserId, bool IsSuperAdmin, HashSet<int>? Held);

    /// <summary>One catalog cell, enough for checks and the change log.</summary>
    private sealed record CatalogCell(string Code, bool IsBaseline);

    private async Task<Caller> CallerAsync(CancellationToken cancellationToken)
    {
        var access = currentUser.Access ?? throw new InvalidOperationException("The request has no checked session.");
        return new Caller(currentUser.RequireUserId(), access.IsSuperAdmin,
            await CallerPermissions.HeldIdsAsync(context, access, cancellationToken));
    }

    /// <summary>
    /// D65 and D16: nobody changes their own permissions or category, and only a super admin
    /// changes a super admin's account — the super admin passes both.
    /// </summary>
    private static Result<UserPermissionsDto>? EditRefusal(Caller caller, ApplicationUser user)
    {
        if (caller.IsSuperAdmin)
            return null;
        if (user.Id == caller.UserId)
            return Result<UserPermissionsDto>.FailureKey("User.CannotEditSelf", HttpStatusCode.BadRequest);
        if (user.IsSuperAdmin)
            return Result<UserPermissionsDto>.FailureKey(ErrorCodes.PermissionDenied, HttpStatusCode.Forbidden);
        return null;
    }

    private Task<ApplicationUser?> LiveUserAsync(string userId, CancellationToken cancellationToken) =>
        context.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);

    private Task<Dictionary<int, CatalogCell>> CatalogAsync(CancellationToken cancellationToken) =>
        context.Permissions
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => new CatalogCell(p.Code, p.IsBaseline), cancellationToken);

    private static HashSet<int> Baseline(Dictionary<int, CatalogCell> catalog) =>
        catalog.Where(c => c.Value.IsBaseline).Select(c => c.Key).ToHashSet();

    private async Task<HashSet<int>> CategoryIdsAsync(int? categoryId, CancellationToken cancellationToken) =>
        (await context.CategoryPermissions
            .Where(c => c.CategoryId == categoryId)
            .Select(c => c.PermissionId)
            .ToListAsync(cancellationToken))
        .ToHashSet();

    /// <summary>Turns the saved rows into <paramref name="wanted"/>; untouched rows keep their history.</summary>
    private void ApplyOverrides(string userId, List<UserPermissionOverride> rows, Dictionary<int, PermissionOverrideKind> wanted, string changedBy)
    {
        var now = DateTime.UtcNow;
        foreach (var row in rows)
        {
            if (!wanted.TryGetValue(row.PermissionId, out var kind))
                context.UserPermissionOverrides.Remove(row);
            else if (row.Kind != kind)
            {
                row.Kind = kind;
                row.ApprovalRequestId = null;
                row.ChangedBy = changedBy;
                row.ChangedAt = now;
            }
        }
        var existing = rows.Select(r => r.PermissionId).ToHashSet();
        context.UserPermissionOverrides.AddRange(wanted
            .Where(w => !existing.Contains(w.Key))
            .Select(w => new UserPermissionOverride
            {
                UserId = userId,
                PermissionId = w.Key,
                Kind = w.Value,
                ChangedBy = changedBy,
                ChangedAt = now
            }));
    }

    /// <summary>
    /// Writes the change guarded by the user's version (a parallel edit → 409), with one change-log
    /// line and «{0} غيّر صلاحياتك» to the user. The save interceptor refreshes their cached access.
    /// </summary>
    private async Task SaveChangeAsync(
        ApplicationUser user, string readVersion, string eventKey, IReadOnlyList<AuditFieldChange> changes,
        Caller caller, CancellationToken cancellationToken)
    {
        context.Entry(user).Property(u => u.ConcurrencyStamp).OriginalValue = readVersion;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        auditTrail.Record(new AuditEvent(
            AuditAreas.UserPermissions, eventKey, nameof(ApplicationUser), user.Id, user.FullName, Changes: changes));
        await context.SaveChangesAsync(cancellationToken);

        if (user.Id == caller.UserId)
            return;
        var changerName = await context.Users
            .Where(u => u.Id == caller.UserId)
            .Select(u => u.FullName)
            .FirstAsync(cancellationToken);
        await notifications.PublishAsync(
            new NotificationMessage(NotificationType.PermissionsChanged, "Notification.PermissionsChanged", [NotificationArg.Of(changerName)]),
            [user.Id],
            cancellationToken);
    }

    /// <summary>The exceptions as two sorted code lists, for the change log.</summary>
    private static (string Granted, string Revoked) Describe(IEnumerable<(int Id, PermissionOverrideKind Kind)> rows, Dictionary<int, CatalogCell> catalog)
    {
        var list = rows.ToList();
        string Codes(PermissionOverrideKind kind) =>
            string.Join(", ", list.Where(r => r.Kind == kind).Select(r => catalog[r.Id].Code).Order());
        return (Codes(PermissionOverrideKind.Grant), Codes(PermissionOverrideKind.Revoke));
    }

    private static List<AuditFieldChange> Diff((string Granted, string Revoked) before, (string Granted, string Revoked) after)
    {
        var changes = new List<AuditFieldChange>();
        if (before.Granted != after.Granted)
            changes.Add(new AuditFieldChange("Granted", Empty(before.Granted), Empty(after.Granted)));
        if (before.Revoked != after.Revoked)
            changes.Add(new AuditFieldChange("Revoked", Empty(before.Revoked), Empty(after.Revoked)));
        return changes;
    }

    private static string? Empty(string text) => text.Length == 0 ? null : text;

    private static IReadOnlyList<HistoryChangeDto> ReadChanges(string? json) =>
        json is null
            ? []
            : (JsonSerializer.Deserialize<List<AuditFieldChange>>(json, AuditFormatting.Json) ?? [])
                .Select(c => new HistoryChangeDto(c.Field, c.Old, c.New))
                .ToList();

    /// <summary>Screen 11 for <paramref name="userId"/>; null when there is no such live user.</summary>
    private async Task<UserPermissionsDto?> ReadAsync(string userId, Caller caller, CancellationToken cancellationToken)
    {
        var user = await context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && !u.IsDeleted)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.UserType,
                u.UserName,
                u.PhoneNumber,
                u.IsSuperAdmin,
                u.PermissionCategoryId,
                CategoryNameAr = u.PermissionCategory == null ? null : u.PermissionCategory.NameAr,
                CategoryNameEn = u.PermissionCategory == null ? null : u.PermissionCategory.NameEn,
                Department = context.Employee
                    .Where(e => e.UserId == u.Id && e.Department != null)
                    .Select(e => e.Department!.Name)
                    .FirstOrDefault(),
                u.ConcurrencyStamp
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (user is null)
            return null;

        var catalog = await CatalogAsync(cancellationToken);
        var baseline = Baseline(catalog);
        var category = await CategoryIdsAsync(user.PermissionCategoryId, cancellationToken);
        var rows = await context.UserPermissionOverrides
            .Where(o => o.UserId == userId)
            .Select(o => new { o.PermissionId, o.Kind })
            .ToListAsync(cancellationToken);
        var grants = rows.Where(r => r.Kind == PermissionOverrideKind.Grant).Select(r => r.PermissionId).ToHashSet();
        var revokes = rows.Where(r => r.Kind == PermissionOverrideKind.Revoke).Select(r => r.PermissionId).ToHashSet();

        var cells = catalog.Keys
            .Order()
            .Select(id => (id, source: EffectivePermissionRules.SourceOf(id, category, baseline, grants, revokes)))
            .Where(c => c.source is not null)
            .Select(c => new UserPermissionCellDto(c.id, c.source!.Value))
            .ToList();
        var granted = cells.Count(c => c.source == PermissionSource.Granted);
        var revoked = cells.Count(c => c.source == PermissionSource.Revoked);

        var mayEdit = caller.IsSuperAdmin || (user.Id != caller.UserId && !user.IsSuperAdmin);
        IReadOnlyList<int> editable = mayEdit
            ? catalog.Where(c => !c.Value.IsBaseline && (caller.Held is null || caller.Held.Contains(c.Key)))
                .Select(c => c.Key).Order().ToList()
            : [];

        var resetPayload = PasswordResetPayload.Write(userId);
        var pendingReset = await context.ApprovalRequests
            .AsNoTracking()
            .Where(r => r.Type == ApprovalType.PasswordReset && r.Status == ApprovalStatus.Pending && r.Payload == resetPayload)
            .OrderBy(r => r.Id)
            .Select(r => new { r.Id, r.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);

        var language = localization.CurrentLanguage;
        return new UserPermissionsDto(
            new PermissionUserDto(user.Id, user.FullName, user.UserType,
                user.UserType == UserType.Employee ? user.UserName : user.PhoneNumber, user.IsSuperAdmin, user.Department),
            user.PermissionCategoryId is { } categoryId
                ? new UserCategoryDto(categoryId, LocalizedNames.Pick(user.CategoryNameAr!, user.CategoryNameEn, language), category.Count)
                : null,
            new UserPermissionSummaryDto(category.Count, granted, revoked, category.Count + granted - revoked),
            cells,
            editable,
            user.ConcurrencyStamp ?? string.Empty,
            pendingReset is null ? null : new PendingPasswordResetDto(pendingReset.Id, DateTime.SpecifyKind(pendingReset.CreatedAt, DateTimeKind.Utc)));
    }
}
