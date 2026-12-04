using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Authorization;

/// <summary>
/// Roles are gone (D63, D69): no token carries a role, so an old
/// <c>[Authorize(Roles = …)]</c> endpoint passes only for the super admin, until its module
/// rewrites it on a permission policy.
/// </summary>
public sealed class SuperAdminRolesHandler(IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<RolesAuthorizationRequirement>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RolesAuthorizationRequirement requirement)
    {
        if (RequestAccess.Get(httpContextAccessor.HttpContext) is { IsActive: true, IsSuperAdmin: true })
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
