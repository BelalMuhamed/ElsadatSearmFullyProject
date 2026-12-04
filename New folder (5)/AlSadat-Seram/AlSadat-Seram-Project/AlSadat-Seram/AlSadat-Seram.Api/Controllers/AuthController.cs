using AlSadat_Seram.Api.Filters;
using Application.DTOs.Authentcation;
using Application.Services.contract.AuthService;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Net;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>
/// Sign-in and sessions (contract M1 §2.1, D50 b). The web's refresh token lives in the HttpOnly cookie
/// <c>sr_rt</c>, set and read only here; the apps (<c>client: "app"</c>) get it in the body.
/// </summary>
[Route("api/auth")]
[ApiController]
public sealed class AuthController(
    IAuthenticationService authenticationService,
    IUserSessionService userSessionService,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>The web refresh cookie.</summary>
    public const string RefreshCookie = "sr_rt";

    /// <summary>The cookie only travels to the auth endpoints.</summary>
    private const string RefreshCookiePath = "/api/auth";

    private string IpAddress => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>
    /// Ends every active session of a user (all devices) and changes their security stamp.
    /// Moves to <c>POST /api/users/{id}/revoke-sessions</c> in M1-S4.
    /// </summary>
    [Authorize(Policy = AdminPermissions.UsersDelete)]
    [HttpPost("revoke-sessions/{targetUserId}")]
    public async Task<IActionResult> RevokeSessions(string targetUserId, CancellationToken ct)
        => HandleResult(await userSessionService.AdminRevokeSessionsAsync(targetUserId, RequireCurrentUserId(), IpAddress, ct));

    /// <summary>Signs in. The answer carries no permissions: <c>GET /api/me/permissions</c>.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto request)
        => Issue(await authenticationService.LoginAsync(request, IpAddress), toBody: request.client == LoginClient.App);

    /// <summary>A new access token. The web sends no body (the cookie); an app sends <c>{ refreshToken }</c>.</summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenDto? request)
    {
        var fromBody = request?.refreshToken;
        var token = fromBody ?? Request.Cookies[RefreshCookie];
        if (string.IsNullOrEmpty(token))
            return HandleResult(Result<AuthResponse>.FailureKey("Auth.SessionExpired", HttpStatusCode.Unauthorized));

        var result = await authenticationService.RefreshTokenAsync(token, IpAddress);
        if (!result.IsSuccess && fromBody is null)
            DeleteRefreshCookie();

        return Issue(result, toBody: fromBody is not null);
    }

    /// <summary>Ends this session: revokes its refresh token if it is the caller's own, and drops the cookie.</summary>
    [Authorize]
    [AllowWhilePasswordChangeRequired]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenDto? request)
    {
        var result = await authenticationService.LogoutAsync(
            request?.refreshToken ?? Request.Cookies[RefreshCookie], RequireCurrentUserId());
        DeleteRefreshCookie();
        return HandleResult(result);
    }

    /// <summary>Ends every session of the caller and changes their stamp (D3).</summary>
    [Authorize]
    [AllowWhilePasswordChangeRequired]
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll()
    {
        var result = await authenticationService.LogoutAllAsync(RequireCurrentUserId());
        DeleteRefreshCookie();
        return HandleResult(result);
    }

    /// <summary>Hands the new refresh token over: in the body for an app, in the cookie for the web.</summary>
    private IActionResult Issue(Result<AuthResponse> result, bool toBody)
    {
        if (result is { IsSuccess: true, Data: { } session })
        {
            if (toBody)
                session.refreshToken = session.IssuedRefreshToken;
            else
                Response.Cookies.Append(RefreshCookie, session.IssuedRefreshToken,
                    RefreshCookieOptions(session.RememberMe ? session.RefreshTokenExpiresAt : null));
        }

        return HandleResult(result);
    }

    private void DeleteRefreshCookie() => Response.Cookies.Delete(RefreshCookie, RefreshCookieOptions(null));

    /// <summary>HttpOnly, Secure, SameSite=Strict, auth endpoints only. Without an expiry it is a session
    /// cookie (no «افتكرني»).</summary>
    private static CookieOptions RefreshCookieOptions(DateTime? expiresAtUtc) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = RefreshCookiePath,
        IsEssential = true,
        Expires = expiresAtUtc is { } at ? new DateTimeOffset(at, TimeSpan.Zero) : null
    };
}
