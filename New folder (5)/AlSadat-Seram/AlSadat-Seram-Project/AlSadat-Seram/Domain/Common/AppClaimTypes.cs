namespace Domain.Common;

/// <summary>
/// Claim names of the access token, shared by <c>JwtService</c> (emitter) and the token validation
/// (reader). Since M1-S3 (D3) the token carries only <c>sub</c>, <c>jti</c>, <c>exp</c> and the stamp;
/// permissions, super admin and «must change password» are read per request from the cache.
/// </summary>
public static class AppClaimTypes
{
    /// <summary>The user's security stamp when the token was issued; a different stamp ends the session.</summary>
    public const string SecurityStamp = "stamp";
}
