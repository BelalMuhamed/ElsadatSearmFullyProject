using Application.DTOs.Authentcation;
using Domain.Common;

namespace AlSadat_Seram.Api.Authentication;

/// <summary>
/// The web's refresh token (contract M1 §2.1, D50 b): the HttpOnly cookie <c>sr_rt</c>, sent only to the
/// auth endpoints. The apps (<c>client: "app"</c>) get the token in the body instead.
/// </summary>
public static class RefreshCookie
{
    /// <summary>The cookie's name.</summary>
    public const string Name = "sr_rt";

    /// <summary>The cookie only travels to the auth endpoints.</summary>
    private const string Path = "/api/auth";

    /// <summary>
    /// Hands a new session's refresh token over: in the body for an app, in the cookie for the web
    /// (a session cookie without «افتكرني»). Does nothing on a failure.
    /// </summary>
    public static void Issue(HttpResponse response, Result<AuthResponse> result, bool toBody)
    {
        if (result is not { IsSuccess: true, Data: { } session })
            return;

        if (toBody)
            session.refreshToken = session.IssuedRefreshToken;
        else
            response.Cookies.Append(Name, session.IssuedRefreshToken, Options(session.RememberMe ? session.RefreshTokenExpiresAt : null));
    }

    /// <summary>Drops the cookie.</summary>
    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options(null));

    /// <summary>HttpOnly, Secure, SameSite=Strict, auth endpoints only. Without an expiry it is a session cookie.</summary>
    private static CookieOptions Options(DateTime? expiresAtUtc) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        IsEssential = true,
        Expires = expiresAtUtc is { } at ? new DateTimeOffset(at, TimeSpan.Zero) : null
    };
}
