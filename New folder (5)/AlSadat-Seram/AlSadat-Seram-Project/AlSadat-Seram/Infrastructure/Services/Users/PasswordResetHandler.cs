using Application.DTOs.Approvals;
using Application.DTOs.Notifications;
using Application.Services.contract.Approvals;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Users;

/// <summary>
/// <c>PasswordReset</c> (contract M1 §1.6, D66): opened without a token by «نسيت كلمة السر». The card
/// has no approve button: it links to the user's page, where <c>POST /api/users/{id}/temporary-password</c>
/// creates the password and closes the request as approved. The deciders are told whose password it is.
/// </summary>
public sealed class PasswordResetHandler(AppDbContext context, ILocalizationService localization) : IApprovalHandler
{
    /// <summary>Why the card can't be approved here: «اعمل كلمة مرور مؤقتة من صفحة المستخدم».</summary>
    public const string UseUserPage = "PasswordReset.UseUserPage";

    /// <inheritdoc />
    public ApprovalType Type => ApprovalType.PasswordReset;

    /// <inheritdoc />
    public string DecidePermission => AdminPermissions.PasswordResetsApprove;

    /// <inheritdoc />
    public async Task<Result<bool>> ValidateSubmitAsync(ApprovalSubmission submission, CancellationToken cancellationToken)
    {
        if (PasswordResetPayload.Read(submission.Payload) is not { } userId
            || !await context.Users.AnyAsync(u => u.Id == userId && !u.IsDeleted && u.Status == UserStatus.Active, cancellationToken))
            return Result<bool>.FailureKey("User.NotFound", HttpStatusCode.NotFound);

        // No SubjectId for a string user id: one pending request per user is checked on the payload text.
        if (await context.ApprovalRequests.AnyAsync(
                r => r.Type == ApprovalType.PasswordReset && r.Status == ApprovalStatus.Pending && r.Payload == submission.Payload,
                cancellationToken))
            return Result<bool>.FailureKey(ApprovalErrorCodes.AlreadyPending, HttpStatusCode.Conflict);

        return Result<bool>.Success(true, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, ApprovalCard>> DescribeAsync(IReadOnlyList<ApprovalSubject> requests, CancellationToken cancellationToken)
    {
        var ids = requests.Select(r => PasswordResetPayload.Read(r.Payload)).OfType<string>().Distinct().ToList();
        var users = await context.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.UserType, u.UserName, u.PhoneNumber })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var blocked = localization.Resolve(UseUserPage);
        var cards = new Dictionary<int, ApprovalCard>();
        foreach (var request in requests)
        {
            if (PasswordResetPayload.Read(request.Payload) is not { } userId || !users.TryGetValue(userId, out var user))
            {
                cards[request.Id] = new ApprovalCard(localization.Resolve("User.NotFound"), BlockedReason: blocked);
                continue;
            }
            var login = user.UserType == UserType.Employee ? user.UserName : user.PhoneNumber;
            cards[request.Id] = new ApprovalCard(
                localization.Resolve("PasswordReset.CardTitle", user.FullName),
                login is null ? null : localization.Resolve("PasswordReset.CardDetails", login),
                blocked,
                new ApprovalLink(ApprovalLinkKind.User, user.Id, user.FullName));
        }
        return cards;
    }

    /// <inheritdoc />
    /// <remarks>Never from the approvals center (D66): the temporary password leaves from one place only.</remarks>
    public Task<Result<bool>> ApproveAsync(ApprovalSubject request, CancellationToken cancellationToken)
        => Task.FromResult(Result<bool>.FailureKey(UseUserPage, HttpStatusCode.Conflict));

    /// <inheritdoc />
    public Task ReleaseAsync(ApprovalSubject request, ApprovalStatus outcome, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public async Task<ApprovalNotificationText?> SubmittedNotificationAsync(ApprovalSubject request, CancellationToken cancellationToken)
    {
        var userId = PasswordResetPayload.Read(request.Payload);
        var name = await context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken);
        return new ApprovalNotificationText("Notification.PasswordResetRequested", [NotificationArg.Of(name ?? string.Empty)]);
    }
}
