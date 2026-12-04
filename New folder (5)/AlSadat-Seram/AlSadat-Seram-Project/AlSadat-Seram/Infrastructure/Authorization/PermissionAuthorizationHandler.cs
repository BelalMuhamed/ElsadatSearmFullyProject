using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Authorization;

/// <summary>
/// Backs every <c>[Authorize(Policy = …)]</c> permission check (D3): reads the request's access, which
/// the token validation already took from the cache (D76) — never the token's claims. The super admin
/// holds everything; a suspended account holds nothing.
/// </summary>
public sealed class PermissionAuthorizationHandler(IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<PermissionRequirement>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var access = RequestAccess.Get(httpContextAccessor.HttpContext);
        if (access is not null && requirement.Permissions.Any(access.Has))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
