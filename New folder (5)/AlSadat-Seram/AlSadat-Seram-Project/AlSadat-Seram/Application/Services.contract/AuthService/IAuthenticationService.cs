using Application.DTOs.Authentcation;
using Application.DTOs.Users;
using Domain.Common;

namespace Application.Services.contract.AuthService;

/// <summary>Sign-in and sessions (contract M1 §2.1). Every failure is a message key (D22).</summary>
public interface IAuthenticationService
{
    /// <summary>
    /// Signs in by phone, user name or email and records <c>LastLoginAt</c>/<c>LastLoginClient</c>.
    /// 401 <c>Auth.InvalidCredentials</c> for an unknown, suspended or wrong-password account alike;
    /// 423 <c>Auth.AccountLocked</c>.
    /// </summary>
    Task<Result<AuthResponse>> LoginAsync(LoginDto request, string ipAddress);

    /// <summary>Rotates a refresh token. Any failure is 401 <c>Auth.SessionExpired</c>; reusing a
    /// revoked token revokes its whole family.</summary>
    Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken, string ipAddress);

    /// <summary>Revokes <paramref name="refreshToken"/> only if it is <paramref name="userId"/>'s own;
    /// always succeeds.</summary>
    Task<Result<string>> LogoutAsync(string? refreshToken, string userId);

    /// <summary>Revokes every session of the user and changes their security stamp (D3), so every
    /// other access token stops at its next request.</summary>
    Task<Result<string>> LogoutAllAsync(string userId);

    /// <summary>
    /// My new password (screen 7, and the forced change after a temporary or initial password): clears
    /// <c>MustChangePassword</c>, ends every session (new stamp) and opens a new one for this device,
    /// answered like a sign-in with <c>Auth.PasswordChanged</c>. 400 <c>Auth.WrongPassword</c>; 400
    /// <c>Common.ValidationFailed</c> on <c>newPassword</c> when it breaks the password rules
    /// or is the current password (D87).
    /// </summary>
    Task<Result<AuthResponse>> ChangePasswordAsync(string userId, ChangeMyPasswordRequest request, string ipAddress, CancellationToken cancellationToken = default);
}
