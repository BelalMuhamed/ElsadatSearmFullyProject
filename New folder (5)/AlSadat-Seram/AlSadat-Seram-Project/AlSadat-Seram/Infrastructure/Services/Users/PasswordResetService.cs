using Application.DTOs.Approvals;
using Application.DTOs.Users;
using Application.Services.contract.Approvals;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Entities.Auth;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Services.AuthServices;
using Microsoft.AspNetCore.Identity;
using System.Net;

namespace Infrastructure.Services.Users;

/// <inheritdoc cref="IPasswordResetService" />
public sealed class PasswordResetService(
    UserManager<ApplicationUser> users,
    IApprovalService approvals,
    AppDbContext context,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    TimeProvider clock) : IPasswordResetService
{
    /// <summary>Every answer takes at least this long, found account or not (D79).</summary>
    public static readonly TimeSpan MinimumAnswerTime = TimeSpan.FromSeconds(1);

    /// <inheritdoc />
    public async Task<Result<bool>> RequestAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var started = clock.GetTimestamp();
        var identifier = request.identifier.Trim();
        var user = await UserIdentifier.FindAsync(users, identifier);

        var opened = false;
        if (user is { IsDeleted: false, Status: UserStatus.Active })
        {
            // A pending request already there (or a race) is refused by the handler; the answer stays the same.
            var submitted = await approvals.SubmitAsync(
                new ApprovalSubmission(ApprovalType.PasswordReset, null, localization.Resolve("PasswordReset.Reason"), PasswordResetPayload.Write(user.Id)),
                cancellationToken);
            opened = submitted.IsSuccess;
        }

        context.AuthAuditLogs.Add(new AuthAuditLog
        {
            EventType = AuthEventType.PasswordResetRequested,
            UserId = user?.Id,
            AttemptedIdentifier = identifier,
            Succeeded = opened,
            IpAddress = currentUser.IpAddress ?? "unknown",
            Detail = opened ? null : user is null ? "Unknown identifier" : "No request opened",
            OccurredAt = clock.GetUtcNow().UtcDateTime
        });
        await context.SaveChangesAsync(cancellationToken);

        var remaining = MinimumAnswerTime - clock.GetElapsedTime(started);
        if (remaining > TimeSpan.Zero)
            await Task.Delay(remaining, clock, cancellationToken);

        return Result<bool>.SuccessKey("Auth.ResetRequested", true, HttpStatusCode.OK);
    }
}
