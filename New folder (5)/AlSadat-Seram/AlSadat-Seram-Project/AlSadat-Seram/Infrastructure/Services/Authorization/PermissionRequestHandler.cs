using Application.Common;
using Application.DTOs.Approvals;
using Application.DTOs.Audit;
using Application.Services.contract.Approvals;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities.Authorization;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Authorization;

/// <summary>
/// <c>PermissionRequest</c> (contract M1 §1.6): approving grants the requester that one permission
/// (<c>ApprovalRequestId</c> = the request), so it reaches them at their next request (D3). The
/// approver must hold it too (D65); the engine tells the requester the outcome.
/// </summary>
public sealed class PermissionRequestHandler(
    AppDbContext context,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    IAuditTrail auditTrail) : IApprovalHandler
{
    /// <inheritdoc />
    public ApprovalType Type => ApprovalType.PermissionRequest;

    /// <inheritdoc />
    public string DecidePermission => AdminPermissions.PermissionRequestsApprove;

    /// <inheritdoc />
    public async Task<Result<bool>> ValidateSubmitAsync(ApprovalSubmission submission, CancellationToken cancellationToken)
    {
        var permissionId = PermissionRequestPayload.Read(submission.Payload);
        var code = await context.Permissions
            .Where(p => p.Id == permissionId)
            .Select(p => p.Code)
            .FirstOrDefaultAsync(cancellationToken);
        if (code is null)
            return Result<bool>.FailureKey("Permission.Unknown", HttpStatusCode.BadRequest);
        if (currentUser.HasPermission(code))
            return Result<bool>.FailureKey("Permission.AlreadyHeld", HttpStatusCode.Conflict);

        // No SubjectId for a string user id: one pending request per (user, permission) is checked here.
        var userId = currentUser.RequireUserId();
        if (await context.ApprovalRequests.AnyAsync(
                r => r.Type == ApprovalType.PermissionRequest && r.Status == ApprovalStatus.Pending
                     && r.CreatedBy == userId && r.Payload == submission.Payload,
                cancellationToken))
            return Result<bool>.FailureKey(ApprovalErrorCodes.AlreadyPending, HttpStatusCode.Conflict);

        return Result<bool>.Success(true, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, ApprovalCard>> DescribeAsync(IReadOnlyList<ApprovalSubject> requests, CancellationToken cancellationToken)
    {
        var ids = requests.Select(r => PermissionRequestPayload.Read(r.Payload)).OfType<int>().Distinct().ToList();
        var permissions = await context.Permissions
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Code, p.Action, p.IsSensitive, p.Screen.NameAr, p.Screen.NameEn })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var requesterIds = requests.Select(r => r.RequestedBy).OfType<string>().Distinct().ToList();
        var requesters = await context.Users
            .AsNoTracking()
            .Where(u => requesterIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.FullName,
                CategoryAr = u.PermissionCategory == null ? null : u.PermissionCategory.NameAr,
                CategoryEn = u.PermissionCategory == null ? null : u.PermissionCategory.NameEn
            })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var language = localization.CurrentLanguage;
        var cards = new Dictionary<int, ApprovalCard>();
        foreach (var request in requests)
        {
            if (PermissionRequestPayload.Read(request.Payload) is not { } id || !permissions.TryGetValue(id, out var permission))
            {
                cards[request.Id] = new ApprovalCard(localization.Resolve("Permission.Unknown"));
                continue;
            }
            var requester = request.RequestedBy is { } by ? requesters.GetValueOrDefault(by) : null;
            var wanted = $"{LocalizedNames.Pick(permission.NameAr, permission.NameEn, language)} · {localization.Resolve($"PermissionAction.{permission.Action}")}";
            var title = localization.Resolve(
                "Permission.RequestCardTitle", requester?.FullName ?? localization.Resolve(NotificationErrorCodes.Someone), wanted);
            var details = requester?.CategoryAr is { } category
                ? localization.Resolve("Permission.RequestCardCategory", LocalizedNames.Pick(category, requester.CategoryEn, language))
                : null;
            var blocked = currentUser.HasPermission(permission.Code) ? null : localization.Resolve("Permission.CannotGrantUnheld");
            cards[request.Id] = new ApprovalCard(title, details, blocked, IsSensitive: permission.IsSensitive);
        }
        return cards;
    }

    /// <inheritdoc />
    public async Task<Result<bool>> ApproveAsync(ApprovalSubject request, CancellationToken cancellationToken)
    {
        var permissionId = PermissionRequestPayload.Read(request.Payload);
        var permission = await context.Permissions
            .Where(p => p.Id == permissionId)
            .Select(p => new { p.Id, p.Code })
            .FirstOrDefaultAsync(cancellationToken);
        if (permission is null)
            return Result<bool>.FailureKey("Permission.Unknown", HttpStatusCode.BadRequest);
        if (!currentUser.HasPermission(permission.Code))
            return Result<bool>.FailureKey("Permission.CannotGrantUnheld", HttpStatusCode.Forbidden);

        var requester = await context.Users.FirstOrDefaultAsync(u => u.Id == request.RequestedBy && !u.IsDeleted, cancellationToken);
        if (requester is null)
            return Result<bool>.FailureKey("User.NotFound", HttpStatusCode.NotFound);

        var inCategory = await context.CategoryPermissions
            .AnyAsync(c => c.CategoryId == requester.PermissionCategoryId && c.PermissionId == permission.Id, cancellationToken);
        var rows = await context.UserPermissionOverrides
            .Where(o => o.UserId == requester.Id)
            .Select(o => new { Row = o, o.Permission.Code })
            .ToListAsync(cancellationToken);
        var row = rows.FirstOrDefault(r => r.Row.PermissionId == permission.Id)?.Row;
        var before = rows.Select(r => (r.Row.Kind, r.Code)).ToList();

        var approverId = currentUser.RequireUserId();
        if (row?.Kind == PermissionOverrideKind.Revoke)
        {
            // Taken away from the category's set: lifting the revoke gives it back.
            context.UserPermissionOverrides.Remove(row);
            if (!inCategory)
                AddGrant(requester.Id, permission.Id, request.Id, approverId);
        }
        else if (row is null && !inCategory)
            AddGrant(requester.Id, permission.Id, request.Id, approverId);
        else
            return Result<bool>.Success(true, HttpStatusCode.OK); // they hold it already: nothing to change

        var after = rows
            .Where(r => r.Row.PermissionId != permission.Id)
            .Select(r => (r.Row.Kind, r.Code))
            .Concat(inCategory ? [] : [(PermissionOverrideKind.Grant, permission.Code)])
            .ToList();

        // Screen 11 open on this user now has an old version: its save gets 409 instead of undoing this.
        requester.ConcurrencyStamp = Guid.NewGuid().ToString();
        auditTrail.Record(new AuditEvent(
            AuditAreas.UserPermissions, "Audit.UserPermissionsChanged", nameof(ApplicationUser), requester.Id, requester.FullName,
            Note: $"#{request.Id}",
            Changes: PermissionExceptionChanges.Between(before, after)));
        return Result<bool>.Success(true, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public Task ReleaseAsync(ApprovalSubject request, ApprovalStatus outcome, CancellationToken cancellationToken) => Task.CompletedTask;

    private void AddGrant(string userId, int permissionId, int approvalRequestId, string approverId) =>
        context.UserPermissionOverrides.Add(new UserPermissionOverride
        {
            UserId = userId,
            PermissionId = permissionId,
            Kind = PermissionOverrideKind.Grant,
            ApprovalRequestId = approvalRequestId,
            ChangedBy = approverId,
            ChangedAt = DateTime.UtcNow
        });
}
