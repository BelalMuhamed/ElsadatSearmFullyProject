using Application.Services.contract.Authorization;
using Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>
/// The permission handler and the old-roles handler read the request's access (D3, D76), never the
/// token: old <c>[Authorize(Roles = …)]</c> endpoints are super_admin-only (D63, D69).
/// </summary>
public class AuthorizationHandlersTests
{
    private static UserAccess Access(bool superAdmin = false, bool active = true, params string[] codes)
        => new("stamp", active, MustChangePassword: false, superAdmin, codes);

    private static async Task<bool> PassesAsync(IAuthorizationHandler handler, IAuthorizationRequirement requirement)
    {
        var context = new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(), resource: null);
        await handler.HandleAsync(context);
        return context.HasSucceeded;
    }

    private static IHttpContextAccessor With(UserAccess? access)
    {
        var httpContext = new DefaultHttpContext();
        if (access is not null)
            RequestAccess.Set(httpContext, access);
        return new HttpContextAccessor { HttpContext = httpContext };
    }

    private static readonly RolesAuthorizationRequirement OldRoles = new(["Admin", "HR"]);
    private static readonly PermissionRequirement UsersView = new("Admin.Users.View");

    [Fact]
    public async Task Super_admin_passes_an_old_roles_endpoint()
        => Assert.True(await PassesAsync(new SuperAdminRolesHandler(With(Access(superAdmin: true))), OldRoles));

    [Fact]
    public async Task Anyone_else_does_not_pass_an_old_roles_endpoint_even_with_a_permission()
        => Assert.False(await PassesAsync(new SuperAdminRolesHandler(With(Access(codes: "HR.Employees.View"))), OldRoles));

    [Fact]
    public async Task A_suspended_super_admin_does_not_pass()
        => Assert.False(await PassesAsync(new SuperAdminRolesHandler(With(Access(superAdmin: true, active: false))), OldRoles));

    [Fact]
    public async Task A_user_with_the_code_passes_the_policy()
        => Assert.True(await PassesAsync(new PermissionAuthorizationHandler(With(Access(codes: "Admin.Users.View"))), UsersView));

    [Fact]
    public async Task A_user_without_the_code_does_not_pass()
        => Assert.False(await PassesAsync(new PermissionAuthorizationHandler(With(Access(codes: "Admin.Users.Export"))), UsersView));

    [Fact]
    public async Task A_super_admin_passes_every_policy()
        => Assert.True(await PassesAsync(new PermissionAuthorizationHandler(With(Access(superAdmin: true))), UsersView));

    [Theory]
    [InlineData("Admin.Users.View", true)]
    [InlineData("Admin.PermissionCategories.View", true)]
    [InlineData("Admin.UserPermissions.View", false)]
    public async Task The_category_list_is_read_by_the_users_screen_too(string code, bool passes)
        => Assert.Equal(passes, await PassesAsync(
            new PermissionAuthorizationHandler(With(Access(codes: code))),
            new PermissionRequirement(Domain.Common.PermissionPolicies.CategoryListReadCodes)));

    [Fact]
    public async Task A_request_without_a_session_passes_nothing()
        => Assert.False(await PassesAsync(new PermissionAuthorizationHandler(With(null)), UsersView));
}
