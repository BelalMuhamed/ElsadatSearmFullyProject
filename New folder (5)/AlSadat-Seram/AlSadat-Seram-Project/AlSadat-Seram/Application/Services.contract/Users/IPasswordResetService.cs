using Application.DTOs.Users;
using Domain.Common;

namespace Application.Services.contract.Users;

/// <summary>«نسيت كلمة المرور» (screen 2, contract M1 §2.1).</summary>
public interface IPasswordResetService
{
    /// <summary>
    /// Opens a <c>PasswordReset</c> request for a live, active account that has none pending, and tells
    /// the holders of <c>Admin.PasswordResets.Approve</c>. Always answers 200 <c>Auth.ResetRequested</c>,
    /// after the same minimum time, so the answer never shows whether the account exists (D79).
    /// </summary>
    Task<Result<bool>> RequestAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
}
