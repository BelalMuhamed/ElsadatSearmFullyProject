using Microsoft.AspNetCore.Http;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Infrastructure.Authorization;

/// <summary>
/// Whose requests the API's global rate limit counts together (D86): a signed-in user's own, whatever
/// the IP, so an office sharing one address doesn't share one limit; everyone else's per IP.
/// </summary>
public static class RateLimitKey
{
    /// <summary>The limit's bucket for this request.</summary>
    public static string For(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            (context.User.FindFirst(ClaimTypes.NameIdentifier) ?? context.User.FindFirst(JwtRegisteredClaimNames.Sub)) is { Value.Length: > 0 } userId)
            return $"user:{userId.Value}";

        return ForIp(context);
    }

    /// <summary>The bucket of the request's IP, signed in or not.</summary>
    // No remote IP (in-memory test server, some proxies): one shared bucket instead of a 500.
    public static string ForIp(HttpContext context) => $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
}
