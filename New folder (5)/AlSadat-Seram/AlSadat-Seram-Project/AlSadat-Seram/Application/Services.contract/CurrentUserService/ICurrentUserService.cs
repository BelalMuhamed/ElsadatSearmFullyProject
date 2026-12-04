using System.Security.Claims;

namespace Application.Services.contract.CurrentUserService;

/// <summary>
/// Resolves the authenticated user EXCLUSIVELY from the request's claims
/// principal (the JWT). Nothing in this codebase should identify "who is
/// acting" any other way — not a DTO field, not a display name matched
/// against the database, not localStorage. Services depend on this
/// interface directly; BaseApiController exposes a thin accessor over it
/// for controller-level concerns.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>ApplicationUser.Id resolved from the token's NameIdentifier /
    /// sub claim. Null when the request is unauthenticated.</summary>
    string? UserId { get; }
    /// <summary>Remote IP of the current request, for audit rows. Null outside a request.
    /// Reflects the proxy address until UseForwardedHeaders is configured.</summary>
    string? IpAddress { get; }
    ClaimsPrincipal? UserPrincipal { get; }

    /// <summary>True when the current request carries an authenticated principal.</summary>
    bool IsAuthenticated { get; }

    /// <summary>What the current request may do, read from the cache when its token was validated
    /// (D3, D76). Null when the request carries no valid session.</summary>
    Authorization.UserAccess? Access { get; }

    /// <summary>True when the current user is an active super admin.</summary>
    bool IsSuperAdmin { get; }

    /// <summary>True when the current user may use <paramref name="permissionCode"/> (super admin: always).</summary>
    bool HasPermission(string permissionCode);

    /// <summary>
    /// Returns <see cref="UserId"/> or throws <see cref="System.InvalidOperationException"/>
    /// when it is null. For call sites where proceeding without an authenticated
    /// user would be a bug, not a business-rule failure to report politely.
    /// </summary>
    string RequireUserId();
}
