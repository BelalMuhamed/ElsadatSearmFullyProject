using Domain.Common;
using Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using System.Security.Claims;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Old <c>[Authorize(Roles = …)]</c> endpoints are super_admin-only once roles are gone (D63, D69).</summary>
public class SuperAdminRolesHandlerTests
{
    private static async Task<bool> PassesAsync(params Claim[] claims)
    {
        var requirement = new RolesAuthorizationRequirement(["Admin", "HR"]);
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        var context = new AuthorizationHandlerContext([requirement], user, resource: null);

        await new SuperAdminRolesHandler().HandleAsync(context);
        return context.HasSucceeded;
    }

    [Fact]
    public async Task Super_admin_passes()
        => Assert.True(await PassesAsync(new Claim(AppClaimTypes.SuperAdmin, "true")));

    [Fact]
    public async Task Anyone_else_does_not_even_with_a_permission()
        => Assert.False(await PassesAsync(new Claim(AppClaimTypes.Permission, "HR.Employees.View")));
}
