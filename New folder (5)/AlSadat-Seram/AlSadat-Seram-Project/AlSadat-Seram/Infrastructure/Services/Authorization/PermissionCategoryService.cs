using Application.Common;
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
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Authorization;

/// <inheritdoc cref="IPermissionCategoryService" />
public sealed class PermissionCategoryService(
    AppDbContext context,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    IUserAccessService userAccess,
    IAuditTrail auditTrail,
    INotificationPublisher notifications) : IPermissionCategoryService
{
    private const string NotFound = "Category.NotFound";
    private const string Saved = "Category.Saved";

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PermissionCategoryListItemDto>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var rows = await context.PermissionCategories
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => new
            {
                c.Id,
                c.NameAr,
                c.NameEn,
                c.Description,
                UserCount = context.Users.Count(u => u.PermissionCategoryId == c.Id && !u.IsDeleted),
                PermissionCount = c.Permissions.Count
            })
            .ToListAsync(cancellationToken);

        var language = localization.CurrentLanguage;
        IReadOnlyList<PermissionCategoryListItemDto> list = rows
            .Select(r => new PermissionCategoryListItemDto(
                r.Id, LocalizedNames.Pick(r.NameAr, r.NameEn, language), r.Description,
                r.UserCount, r.PermissionCount, r.PermissionCount == 0,
                SeedPermissionCategories.IsForNewAccounts(r.Id)))
            .ToList();
        return Result<IReadOnlyList<PermissionCategoryListItemDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<PermissionCategoryDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await context.PermissionCategories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.NameAr,
                c.NameEn,
                c.Description,
                c.RowVersion,
                PermissionIds = c.Permissions.Select(p => p.PermissionId).ToList(),
                SensitiveCount = c.Permissions.Count(p => p.Permission.IsSensitive),
                UserCount = context.Users.Count(u => u.PermissionCategoryId == c.Id && !u.IsDeleted)
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (category is null)
            return Result<PermissionCategoryDetailsDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var caller = await CallerAsync(cancellationToken);
        // Their own category, or one holding something they don't: nothing to tick (D65).
        IReadOnlyList<int> editable = [];
        if (!caller.IsOwn(id) && CallerPermissions.HoldsAll(caller.Held, category.PermissionIds))
        {
            var tickable = await context.Permissions
                .Where(p => !p.IsBaseline)
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);
            editable = tickable.Where(caller.Holds).ToList();
        }

        return Result<PermissionCategoryDetailsDto>.Success(new PermissionCategoryDetailsDto(
            category.Id, category.NameAr, category.NameEn, category.Description,
            category.PermissionIds, category.UserCount, category.SensitiveCount,
            Convert.ToBase64String(category.RowVersion), editable), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> CreateAsync(PermissionCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var permissions = await ResolvePermissionsAsync(request.permissionIds, cancellationToken);
        if (permissions is null)
            return Result<CreatedIdDto>.FailureKey("Permission.Unknown", HttpStatusCode.BadRequest);

        var caller = await CallerAsync(cancellationToken);
        if (!CallerPermissions.HoldsAll(caller.Held, permissions.Keys))
            return Result<CreatedIdDto>.FailureKey("Permission.CannotGrantUnheld", HttpStatusCode.Forbidden);
        if (await NameTakenAsync(request, exceptId: null, cancellationToken))
            return Result<CreatedIdDto>.FailureKey("Category.NameTaken", HttpStatusCode.Conflict);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var category = new PermissionCategory
        {
            NameAr = request.nameAr.Trim(),
            NameEn = Blank(request.nameEn),
            Description = Blank(request.description)
        };
        context.PermissionCategories.Add(category);
        await context.SaveChangesAsync(cancellationToken);

        context.CategoryPermissions.AddRange(permissions.Keys.Select(p => new CategoryPermission { CategoryId = category.Id, PermissionId = p }));
        RecordPermissionChange(category, added: permissions.Values, removed: []);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(category.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<PermissionCategoryPreviewDto>> PreviewAsync(int id, PermissionCategoryPreviewRequest request, CancellationToken cancellationToken = default)
    {
        if (!await context.PermissionCategories.AnyAsync(c => c.Id == id, cancellationToken))
            return Result<PermissionCategoryPreviewDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        var permissions = await ResolvePermissionsAsync(request.permissionIds, cancellationToken);
        if (permissions is null)
            return Result<PermissionCategoryPreviewDto>.FailureKey("Permission.Unknown", HttpStatusCode.BadRequest);

        var current = await context.CategoryPermissions
            .Where(c => c.CategoryId == id)
            .Select(c => c.PermissionId)
            .ToListAsync(cancellationToken);
        var added = permissions.Keys.Except(current).Order().ToList();
        var removed = current.Except(permissions.Keys).Order().ToList();
        var sensitiveAdded = await context.Permissions
            .Where(p => added.Contains(p.Id) && p.IsSensitive)
            .Select(p => p.Id)
            .OrderBy(p => p)
            .ToListAsync(cancellationToken);
        var affectedUsers = await UsersOf(id).CountAsync(cancellationToken);

        return Result<PermissionCategoryPreviewDto>.Success(
            new PermissionCategoryPreviewDto(added, removed, affectedUsers, sensitiveAdded), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, UpdatePermissionCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await context.PermissionCategories
            .Include(c => c.Permissions)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (!TryReadRowVersion(request.rowVersion, out var rowVersion))
            return Result<CreatedIdDto>.ValidationFailure(new Dictionary<string, string[]> { ["rowVersion"] = ["Common.InvalidBody"] });

        var caller = await CallerAsync(cancellationToken);
        if (caller.IsOwn(id))
            return Result<CreatedIdDto>.FailureKey("Category.CannotEditOwn", HttpStatusCode.BadRequest);

        var permissions = await ResolvePermissionsAsync(request.permissionIds, cancellationToken);
        if (permissions is null)
            return Result<CreatedIdDto>.FailureKey("Permission.Unknown", HttpStatusCode.BadRequest);

        var current = category.Permissions.Select(p => p.PermissionId).ToList();
        if (!CallerPermissions.HoldsAll(caller.Held, current.Concat(permissions.Keys)))
            return Result<CreatedIdDto>.FailureKey("Permission.CannotGrantUnheld", HttpStatusCode.Forbidden);
        if (await NameTakenAsync(request, exceptId: id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey("Category.NameTaken", HttpStatusCode.Conflict);

        var addedIds = permissions.Keys.Except(current).ToList();
        var removedIds = current.Except(permissions.Keys).ToList();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        context.Entry(category).Property(c => c.RowVersion).OriginalValue = rowVersion;
        category.NameAr = request.nameAr.Trim();
        category.NameEn = Blank(request.nameEn);
        category.Description = Blank(request.description);
        // The row is written even when only the cells change, so its version guards those too.
        category.UpdatedAt = DateTime.UtcNow;

        var usersToTell = new List<string>();
        if (addedIds.Count > 0 || removedIds.Count > 0)
        {
            context.CategoryPermissions.RemoveRange(category.Permissions.Where(p => removedIds.Contains(p.PermissionId)));
            context.CategoryPermissions.AddRange(addedIds.Select(p => new CategoryPermission { CategoryId = id, PermissionId = p }));
            var removedCodes = await context.Permissions
                .Where(p => removedIds.Contains(p.Id))
                .Select(p => p.Code)
                .ToListAsync(cancellationToken);
            RecordPermissionChange(category, added: addedIds.Select(p => permissions[p]), removed: removedCodes);
            await DropRedundantExceptionsAsync(category, permissions.Keys.ToHashSet(), cancellationToken);
            usersToTell = await UsersOf(id).ToListAsync(cancellationToken);
        }
        await context.SaveChangesAsync(cancellationToken);

        if (usersToTell.Count > 0)
            await NotifyAsync(usersToTell, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // Category cells are not watched by the save interceptor: the users on it are refreshed here (D3).
        if (usersToTell.Count > 0)
            await userAccess.InvalidateAsync(await context.Users
                .Where(u => u.PermissionCategoryId == id)
                .Select(u => u.Id)
                .ToListAsync(CancellationToken.None), CancellationToken.None);

        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await context.PermissionCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        if (SeedPermissionCategories.IsForNewAccounts(id))
            return Result<CreatedIdDto>.FailureKey("Category.ForNewAccounts", HttpStatusCode.Conflict);

        var userCount = await context.Users.CountAsync(u => u.PermissionCategoryId == id && !u.IsDeleted, cancellationToken);
        if (userCount > 0)
            return Result<CreatedIdDto>.FailureKey("Category.InUse", HttpStatusCode.Conflict, userCount);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Deleted accounts may still point at it; they lose the link, not the category's history.
        foreach (var user in await context.Users.Where(u => u.PermissionCategoryId == id).ToListAsync(cancellationToken))
            user.PermissionCategoryId = null;
        await context.CategoryPermissions.Where(c => c.CategoryId == id).ExecuteDeleteAsync(cancellationToken);
        context.PermissionCategories.Remove(category);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<CreatedIdDto>.SuccessKey("Category.Deleted", new CreatedIdDto(id));
    }

    /// <summary>Who is asking: what they hold and which category they are on.</summary>
    private sealed record Caller(HashSet<int>? Held, int? CategoryId, bool IsSuperAdmin)
    {
        /// <summary>Their own category, which only the super admin edits (D65).</summary>
        public bool IsOwn(int categoryId) => !IsSuperAdmin && CategoryId == categoryId;

        public bool Holds(int permissionId) => Held is null || Held.Contains(permissionId);
    }

    private async Task<Caller> CallerAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();
        var access = currentUser.Access ?? throw new InvalidOperationException("The request has no checked session.");
        var categoryId = await context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.PermissionCategoryId)
            .FirstOrDefaultAsync(cancellationToken);
        return new Caller(await CallerPermissions.HeldIdsAsync(context, access, cancellationToken), categoryId, access.IsSuperAdmin);
    }

    /// <summary>
    /// The requested cells as id → code, baseline ones left out (everyone holds them); null when one
    /// of the ids is not in the catalog.
    /// </summary>
    private async Task<Dictionary<int, string>?> ResolvePermissionsAsync(IEnumerable<int> permissionIds, CancellationToken cancellationToken)
    {
        var ids = permissionIds.Distinct().ToList();
        var found = await context.Permissions
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Code, p.IsBaseline })
            .ToListAsync(cancellationToken);
        return found.Count != ids.Count
            ? null
            : found.Where(p => !p.IsBaseline).ToDictionary(p => p.Id, p => p.Code);
    }

    private Task<bool> NameTakenAsync(PermissionCategoryRequest request, int? exceptId, CancellationToken cancellationToken)
    {
        var nameAr = request.nameAr.Trim();
        var nameEn = Blank(request.nameEn);
        return context.PermissionCategories.AnyAsync(
            c => c.Id != exceptId && (c.NameAr == nameAr || (nameEn != null && c.NameEn == nameEn)),
            cancellationToken);
    }

    /// <summary>The live users on the category, who are told of a change.</summary>
    private IQueryable<string> UsersOf(int categoryId) =>
        context.Users
            .Where(u => u.PermissionCategoryId == categoryId && !u.IsDeleted && u.Status == UserStatus.Active)
            .Select(u => u.Id);

    /// <summary>
    /// Deletes the exceptions of the category's users that its new cells make pointless (D91): a grant
    /// of what it now gives, a revoke of what it no longer has. Each user's history says so.
    /// </summary>
    private async Task DropRedundantExceptionsAsync(PermissionCategory category, HashSet<int> cells, CancellationToken cancellationToken)
    {
        var exceptions = await context.UserPermissionOverrides
            .Include(o => o.Permission)
            .Include(o => o.User)
            .Where(o => o.User.PermissionCategoryId == category.Id)
            .ToListAsync(cancellationToken);

        foreach (var ofUser in exceptions.GroupBy(o => o.User))
        {
            var (grants, revokes) = EffectivePermissionRules.Normalize(
                cells, baseline: new HashSet<int>(), // an exception is never saved for a baseline permission
                ofUser.Where(o => o.Kind == PermissionOverrideKind.Grant).Select(o => o.PermissionId),
                ofUser.Where(o => o.Kind == PermissionOverrideKind.Revoke).Select(o => o.PermissionId));
            var redundant = ofUser.Where(o => !grants.Contains(o.PermissionId) && !revokes.Contains(o.PermissionId)).ToList();
            if (redundant.Count == 0)
                continue;

            context.UserPermissionOverrides.RemoveRange(redundant);
            auditTrail.Record(new AuditEvent(
                AuditAreas.UserPermissions, "Audit.UserExceptionsDropped", nameof(ApplicationUser), ofUser.Key.Id, ofUser.Key.FullName,
                Changes: PermissionExceptionChanges.Between(
                    ofUser.Select(o => (o.Kind, o.Permission.Code)).ToList(),
                    ofUser.Except(redundant).Select(o => (o.Kind, o.Permission.Code)).ToList())));
        }
    }

    /// <summary>One change-log line «added …, removed …» with the codes (the cells are not audited row by row).</summary>
    private void RecordPermissionChange(PermissionCategory category, IEnumerable<string> added, IEnumerable<string> removed)
    {
        var changes = new List<AuditFieldChange>();
        var addedText = string.Join(", ", added.Order());
        var removedText = string.Join(", ", removed.Order());
        if (addedText.Length > 0)
            changes.Add(new AuditFieldChange("Added", null, addedText));
        if (removedText.Length > 0)
            changes.Add(new AuditFieldChange("Removed", removedText, null));
        if (changes.Count == 0)
            return;

        auditTrail.Record(new AuditEvent(
            AuditAreas.PermissionCategories, "Audit.CategoryPermissionsChanged", nameof(PermissionCategory),
            category.Id.ToString(), category.NameAr, Changes: changes));
    }

    /// <summary>«{0} غيّر صلاحياتك» to everyone on the category; it can't be muted (D44).</summary>
    private async Task NotifyAsync(IReadOnlyCollection<string> userIds, CancellationToken cancellationToken)
    {
        var changerId = currentUser.RequireUserId();
        var changerName = await context.Users
            .Where(u => u.Id == changerId)
            .Select(u => u.FullName)
            .FirstAsync(cancellationToken);
        await notifications.PublishAsync(
            new NotificationMessage(NotificationType.PermissionsChanged, "Notification.PermissionsChanged", [NotificationArg.Of(changerName)]),
            userIds.Where(u => u != changerId).ToList(),
            cancellationToken);
    }

    private static bool TryReadRowVersion(string text, out byte[] rowVersion)
    {
        rowVersion = new byte[8];
        return Convert.TryFromBase64String(text, rowVersion, out var written) && written == rowVersion.Length;
    }

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
