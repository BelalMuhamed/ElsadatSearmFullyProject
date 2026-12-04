using Application.DTOs.Files;
using Application.DTOs.Users;
using Domain.Common;

namespace Application.Services.contract.Users;

/// <summary>
/// The users screen (10) and the account actions on another user (contract M1 §2.3). The permission
/// cells of screen 11 are <c>IUserPermissionService</c>.
/// </summary>
public interface IUserAdminService
{
    /// <summary>One page of users with the filters, sorted by name, and the counts of the type tabs.</summary>
    Task<Result<UserListResult>> ListAsync(UserListQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// The list as Excel or PDF (D59): the picked rows, one page, or every row with the filters.
    /// 400 <c>Export.UnknownColumn</c> for a column key that isn't on the screen; 400
    /// <c>Export.TooManyRows</c> above the export limit.
    /// </summary>
    Task<Result<FileDownload>> ExportAsync(UserExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Suspends the account with a reason: every session ends at once (refresh tokens revoked, new
    /// security stamp) and the change log keeps «نشط ← موقوف · السبب». Returns the user's new row.
    /// 400 <c>User.SuspendReasonRequired</c> / <c>User.CannotSuspendSelf</c>; 403
    /// <c>User.CannotSuspendSuperAdmin</c> (unless the caller is one); 409 <c>User.AlreadySuspended</c>.
    /// </summary>
    Task<Result<UserListItemDto>> SuspendAsync(string userId, SuspendUserRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lets a suspended account sign in again; the reason is cleared. 409 <c>User.NotSuspended</c>;
    /// 409 <c>User.DeletedInModule</c> for an account deleted by the old employee/representative screens (D77);
    /// 403 <c>User.SuperAdminOnly</c> for a super admin's account unless the caller is one.
    /// </summary>
    Task<Result<UserListItemDto>> ReactivateAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends every session of the user (all devices) and changes their stamp, so their access tokens stop
    /// at the next request. Allowed on one's own account; 403 <c>User.SuperAdminOnly</c> as above.
    /// </summary>
    Task<Result<UserListItemDto>> RevokeSessionsAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// A new one-time password (D66), returned once and never logged: the user must change it at sign-in,
    /// every session ends, a lockout is lifted, and their pending <c>PasswordReset</c> request is closed
    /// as approved in the same save. 400 <c>User.CannotEditSelf</c>; 403 <c>User.SuperAdminOnly</c>;
    /// 409 <c>User.DeletedInModule</c>.
    /// </summary>
    Task<Result<TemporaryPasswordDto>> CreateTemporaryPasswordAsync(string userId, CancellationToken cancellationToken = default);
}
