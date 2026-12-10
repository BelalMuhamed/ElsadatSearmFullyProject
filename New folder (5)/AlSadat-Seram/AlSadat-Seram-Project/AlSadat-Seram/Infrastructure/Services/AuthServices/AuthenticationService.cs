using Application.DTOs.Authentcation;
using Application.DTOs.Users;
using Application.Services.contract.AuthService;
using Application.Services.contract.JwtService;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities.Auth;
using Domain.Entities.Users;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Services.AuthServices;

/// <inheritdoc />
public class AuthenticationService(
    UserManager<ApplicationUser> _userManager,
    SignInManager<ApplicationUser> _signInManager,
    IJwtService _jwtService,
    AppDbContext _context,
    IOptions<AuthSessionOptions> _sessionOptions,
    IOptions<IdentityOptions> _identityOptions,
    ILocalizationService _localization) : IAuthenticationService
{
    private const string InvalidCredentials = "Auth.InvalidCredentials";
    private const string AccountLocked = "Auth.AccountLocked";
    private const string SessionExpired = "Auth.SessionExpired";

    /// <summary>Sliding lifetime of a refresh token, renewed on each rotation.</summary>
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    // ── Identifier resolution: phone → username → email, first match wins (A-3) ──
    private Task<ApplicationUser?> ResolveUserAsync(string identifier) => UserIdentifier.FindAsync(_userManager, identifier);

    private async Task LogAuthEventAsync(AuthEventType type, string? userId, string? attemptedIdentifier,
        bool succeeded, string ipAddress, string? detail = null)
    {
        _context.AuthAuditLogs.Add(new AuthAuditLog
        {
            EventType = type,
            UserId = userId,
            AttemptedIdentifier = attemptedIdentifier,
            Succeeded = succeeded,
            IpAddress = ipAddress,
            Detail = detail,
            OccurredAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
    }

    /// <summary>The password rules' messages (contract M1 §3.1); a rule without its own key gets <c>Password.Invalid</c>.</summary>
    private string PasswordRuleMessage(IdentityError error) => error.Code switch
    {
        nameof(IdentityErrorDescriber.PasswordTooShort) => _localization.Resolve("Password.TooShort", _identityOptions.Value.Password.RequiredLength),
        nameof(IdentityErrorDescriber.PasswordRequiresDigit) => _localization.Resolve("Password.RequiresDigit"),
        nameof(IdentityErrorDescriber.PasswordRequiresLower) => _localization.Resolve("Password.RequiresLower"),
        _ => _localization.Resolve("Password.Invalid")
    };

    private static byte[] Hash(string rawToken) => SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));

    /// <summary>A new refresh token for the user (not saved yet) and its raw value.</summary>
    private static (RefreshToken Entity, string Raw) NewRefreshToken(
        ApplicationUser user, string ipAddress, Guid familyId, DateTime absoluteExpiresAt, bool rememberMe)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var now = DateTime.UtcNow;
        return (new RefreshToken
        {
            UserId = user.Id,
            TokenHash = Hash(raw),
            FamilyId = familyId,
            SecurityStampSnapshot = user.SecurityStamp ?? string.Empty,
            CreatedAt = now,
            CreatedByIp = ipAddress,
            ExpiresAt = now.Add(RefreshTokenLifetime),
            AbsoluteExpiresAt = absoluteExpiresAt,
            RememberMe = rememberMe
        }, raw);
    }

    /// <summary>
    /// The answer for a session: an access token carrying the user and the stamp only (D3). The language
    /// is the user's saved preference (contract M1 §1.5), which the frontend switches to after sign-in.
    /// </summary>
    private async Task<AuthResponse> BuildResponseAsync(ApplicationUser user, string rawRefreshToken, RefreshToken refreshToken)
    {
        var language = await _context.UserPreferences
            .Where(p => p.UserId == user.Id)
            .Select(p => p.Language)
            .FirstOrDefaultAsync() ?? UserPreferences.DefaultLanguage;
        var accessToken = _jwtService.GenerateToken(new TokenGenerationRequest(user.Id, user.SecurityStamp ?? string.Empty));
        return new AuthResponse
        {
            accessToken = accessToken.Token,
            accessTokenExpiresAt = accessToken.ExpiresAtUtc,
            mustChangePassword = user.MustChangePassword,
            user = new AuthUserDto(user.Id, user.FullName, user.UserName, user.UserType, user.IsSuperAdmin, language),
            IssuedRefreshToken = rawRefreshToken,
            RefreshTokenExpiresAt = refreshToken.AbsoluteExpiresAt,
            RememberMe = refreshToken.RememberMe
        };
    }

    /// <inheritdoc />
    public async Task<Result<AuthResponse>> LoginAsync(LoginDto request, string ipAddress)
    {
        var identifier = request.identifier.Trim();
        var user = await ResolveUserAsync(identifier);

        if (user == null)
        {
            await LogAuthEventAsync(AuthEventType.LoginFailed, null, identifier, false, ipAddress, "Unknown identifier");
            return Result<AuthResponse>.FailureKey(InvalidCredentials, HttpStatusCode.Unauthorized);
        }

        if (user.IsDeleted || user.Status == UserStatus.Suspended)
        {
            // Same answer as a wrong password — never reveal the account's state (H-3).
            await LogAuthEventAsync(AuthEventType.LoginFailed, user.Id, identifier, false, ipAddress, "Account deactivated");
            return Result<AuthResponse>.FailureKey(InvalidCredentials, HttpStatusCode.Unauthorized);
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.password, lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            await LogAuthEventAsync(AuthEventType.AccountLockedOut, user.Id, identifier, false, ipAddress);
            return Result<AuthResponse>.FailureKey(AccountLocked, HttpStatusCode.Locked);
        }

        if (!signInResult.Succeeded)
        {
            await LogAuthEventAsync(AuthEventType.LoginFailed, user.Id, identifier, false, ipAddress, "Wrong password");
            return Result<AuthResponse>.FailureKey(InvalidCredentials, HttpStatusCode.Unauthorized);
        }

        var (refreshToken, raw) = NewRefreshToken(user, ipAddress, Guid.NewGuid(),
            DateTime.UtcNow.AddDays(_sessionOptions.Value.AbsoluteSessionDays), request.rememberMe);

        // Saved with the refresh token.
        user.LastLoginAt = DateTime.UtcNow;
        user.LastLoginClient = request.client;
        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        await LogAuthEventAsync(AuthEventType.LoginSucceeded, user.Id, identifier, true, ipAddress);
        return Result<AuthResponse>.Success(await BuildResponseAsync(user, raw, refreshToken), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<AuthResponse>> RefreshTokenAsync(string refreshToken, string ipAddress)
    {
        var hash = Hash(refreshToken);
        var existing = await _context.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (existing?.User == null)
            return Result<AuthResponse>.FailureKey(SessionExpired, HttpStatusCode.Unauthorized);

        // Reuse detection: presenting an already-revoked token means the token was
        // stolen and the legitimate flow already rotated past it — revoke the whole
        // family and treat this as a security event (S-2).
        if (existing.RevokedAt != null)
        {
            var family = await _context.RefreshTokens
                .Where(t => t.FamilyId == existing.FamilyId && t.RevokedAt == null)
                .ToListAsync();

            foreach (var t in family)
            {
                t.RevokedAt = DateTime.UtcNow;
                t.RevokedByIp = ipAddress;
                t.RevokedReason = RevokedReason.ReuseDetected;
            }
            await _context.SaveChangesAsync();
            await LogAuthEventAsync(AuthEventType.RefreshTokenReuseDetected, existing.UserId, null, false, ipAddress);

            return Result<AuthResponse>.FailureKey(SessionExpired, HttpStatusCode.Unauthorized);
        }

        if (existing.IsExpired)
            return Result<AuthResponse>.FailureKey(SessionExpired, HttpStatusCode.Unauthorized);

        var user = existing.User;
        RevokedReason? endReason =
            user.IsDeleted || user.Status == UserStatus.Suspended ? RevokedReason.UserDeactivated
            : existing.SecurityStampSnapshot != (user.SecurityStamp ?? string.Empty) ? RevokedReason.RoleChanged
            : null;

        if (endReason is not null)
        {
            existing.RevokedAt = DateTime.UtcNow;
            existing.RevokedByIp = ipAddress;
            existing.RevokedReason = endReason;
            await _context.SaveChangesAsync();
            return Result<AuthResponse>.FailureKey(SessionExpired, HttpStatusCode.Unauthorized);
        }

        // Rotate: a new token in the same family, never past the family's absolute expiry.
        var (newRefreshToken, raw) = NewRefreshToken(
            user, ipAddress, existing.FamilyId, existing.AbsoluteExpiresAt, existing.RememberMe);

        await using var tx = await _context.Database.BeginTransactionAsync();

        var claimed = await _context.RefreshTokens
            .Where(t => t.Id == existing.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedAt, DateTime.UtcNow)
                .SetProperty(t => t.RevokedByIp, ipAddress)
                .SetProperty(t => t.RevokedReason, RevokedReason.Rotated));

        if (claimed == 0)
        {
            await tx.RollbackAsync();
            return Result<AuthResponse>.FailureKey(SessionExpired, HttpStatusCode.Unauthorized);
        }

        _context.RefreshTokens.Add(newRefreshToken);
        await _context.SaveChangesAsync();          // newRefreshToken.Id is real now

        await _context.RefreshTokens
            .Where(t => t.Id == existing.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ReplacedByTokenId, newRefreshToken.Id));

        await tx.CommitAsync();

        await LogAuthEventAsync(AuthEventType.TokenRefreshed, user.Id, null, true, ipAddress);
        return Result<AuthResponse>.Success(await BuildResponseAsync(user, raw, newRefreshToken), HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<string>> LogoutAsync(string? refreshToken, string userId)
    {
        if (!string.IsNullOrEmpty(refreshToken))
        {
            var hash = Hash(refreshToken);
            var token = await _context.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == hash && t.UserId == userId && t.RevokedAt == null);

            if (token != null)
            {
                token.RevokedAt = DateTime.UtcNow;
                token.RevokedReason = RevokedReason.Logout;
                await _context.SaveChangesAsync();
                await LogAuthEventAsync(AuthEventType.LogoutSingle, userId, null, true, "self");
            }
        }

        return Result<string>.SuccessKey("Auth.LoggedOut", userId, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<string>> LogoutAllAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return Result<string>.FailureKey("Auth.UserNotFound", HttpStatusCode.NotFound);

        await using var tx = await _context.Database.BeginTransactionAsync();

        var tokens = await _context.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync();

        foreach (var t in tokens)
        {
            t.RevokedAt = DateTime.UtcNow;
            t.RevokedReason = RevokedReason.LogoutAll;
        }
        await _context.SaveChangesAsync();

        // A new stamp ends every other access token at its next request (D3); the commit also
        // forgets the user's cached access (UserAccessInvalidationInterceptor).
        var stampResult = await _userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            await tx.RollbackAsync();
            throw new InvalidOperationException("Could not change the security stamp on logout-all.");
        }

        await tx.CommitAsync();

        await LogAuthEventAsync(AuthEventType.LogoutAll, userId, null, true, "self");
        return Result<string>.SuccessKey("Auth.LoggedOutAllDevices", userId, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<AuthResponse>> ChangePasswordAsync(string userId, ChangeMyPasswordRequest request, string ipAddress, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result<AuthResponse>.FailureKey(SessionExpired, HttpStatusCode.Unauthorized);

        if (!await _userManager.CheckPasswordAsync(user, request.currentPassword))
        {
            await LogAuthEventAsync(AuthEventType.PasswordChanged, user.Id, null, false, ipAddress, "Wrong current password");
            return Result<AuthResponse>.FailureKey("Auth.WrongPassword", HttpStatusCode.BadRequest);
        }

        var broken = new List<string>();
        foreach (var validator in _userManager.PasswordValidators)
        {
            var check = await validator.ValidateAsync(_userManager, user, request.newPassword);
            broken.AddRange(check.Errors.Select(PasswordRuleMessage));
        }
        // D87: whoever sent a temporary (or initial) password must not keep knowing it.
        if (string.Equals(request.newPassword, request.currentPassword, StringComparison.Ordinal))
            broken.Add(_localization.Resolve("Password.SameAsCurrent"));
        if (broken.Count > 0)
            return Result<AuthResponse>.ValidationFailure(
                new Dictionary<string, string[]> { [nameof(request.newPassword)] = broken.Distinct().ToArray() });

        var now = DateTime.UtcNow;
        user.PasswordHash = _userManager.PasswordHasher.HashPassword(user, request.newPassword);
        user.MustChangePassword = false;
        await UserSessions.EndAllAsync(_context, user, RevokedReason.PasswordChanged, now, ipAddress, cancellationToken);

        // The new session takes the new stamp, so it is the only one that keeps working.
        var (refreshToken, raw) = NewRefreshToken(user, ipAddress, Guid.NewGuid(),
            now.AddDays(_sessionOptions.Value.AbsoluteSessionDays), request.rememberMe);
        user.LastLoginClient = request.client;
        _context.RefreshTokens.Add(refreshToken);
        _context.AuthAuditLogs.Add(new AuthAuditLog
        {
            EventType = AuthEventType.PasswordChanged,
            UserId = user.Id,
            Succeeded = true,
            IpAddress = ipAddress,
            OccurredAt = now
        });
        await _context.SaveChangesAsync(cancellationToken);

        return Result<AuthResponse>.SuccessKey("Auth.PasswordChanged", await BuildResponseAsync(user, raw, refreshToken));
    }
}
