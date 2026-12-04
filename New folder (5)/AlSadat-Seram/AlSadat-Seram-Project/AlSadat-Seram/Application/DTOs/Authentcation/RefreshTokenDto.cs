using Domain.Enums;
using System.Text.Json.Serialization;

namespace Application.DTOs.Authentcation;

/// <summary>
/// <c>POST /api/auth/refresh</c> and <c>/logout</c> body: the apps send their refresh token here; the
/// web sends nothing and the API reads its <c>sr_rt</c> cookie (D50 b).
/// </summary>
public class RefreshTokenDto
{
    public string? refreshToken { get; set; }
}

/// <summary>The answer of login, refresh and (M1-S4) password change (contract M1 §2.1).</summary>
public class AuthResponse
{
    public string accessToken { get; set; } = string.Empty;
    public DateTime accessTokenExpiresAt { get; set; }

    /// <summary>Apps only; null on the web, where it travels in the HttpOnly cookie.</summary>
    public string? refreshToken { get; set; }

    /// <summary>True while the user must change the initial password: only that screen is open.</summary>
    public bool mustChangePassword { get; set; }

    public AuthUserDto user { get; set; } = null!;

    /// <summary>The refresh token just issued; the controller puts it in the cookie or the body.</summary>
    [JsonIgnore]
    public string IssuedRefreshToken { get; set; } = string.Empty;

    /// <summary>When the web cookie expires, if it should outlive the browser.</summary>
    [JsonIgnore]
    public DateTime RefreshTokenExpiresAt { get; set; }

    /// <summary>«افتكرني» of the session.</summary>
    [JsonIgnore]
    public bool RememberMe { get; set; }
}

/// <summary>Who signed in. Permissions are not here: <c>GET /api/me/permissions</c> (D3).</summary>
public sealed record AuthUserDto(
    string id,
    string fullName,
    string? userName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] UserType userType,
    bool isSuperAdmin,
    string language);
