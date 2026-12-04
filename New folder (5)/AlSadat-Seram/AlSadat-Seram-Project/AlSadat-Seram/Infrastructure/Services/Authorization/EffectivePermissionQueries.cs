using Domain.Entities.Authorization;
using Domain.Enums;
using Infrastructure.Data;

namespace Infrastructure.Services.Authorization;

/// <summary>
/// The effective permissions as SQL (contract M1 §1.4): <c>(Category ∪ Grants ∪ Baseline) − Revokes</c>,
/// a revoke never touching a baseline permission. The super admin and the suspended account are
/// the caller's business: these queries answer for an ordinary active user.
/// </summary>
internal static class EffectivePermissionQueries
{
    /// <summary>The permission codes a user holds through their category, grants and the baseline.</summary>
    public static IQueryable<string> CodesOf(AppDbContext context, string userId, int? categoryId) =>
        context.Permissions
            .Where(p => p.IsBaseline
                        || ((context.CategoryPermissions.Any(c => c.CategoryId == categoryId && c.PermissionId == p.Id)
                             || context.UserPermissionOverrides.Any(o => o.UserId == userId && o.PermissionId == p.Id
                                                                         && o.Kind == PermissionOverrideKind.Grant))
                            && !context.UserPermissionOverrides.Any(o => o.UserId == userId && o.PermissionId == p.Id
                                                                         && o.Kind == PermissionOverrideKind.Revoke)))
            .Select(p => p.Code);

    /// <summary>Ids of the active users who hold <paramref name="permissionCode"/>, super admins included.</summary>
    public static IQueryable<string> HoldersOf(AppDbContext context, string permissionCode) =>
        context.Users
            .Where(u => !u.IsDeleted && u.Status == UserStatus.Active)
            .Where(u => u.IsSuperAdmin
                        || context.Permissions.Any(p => p.Code == permissionCode
                            && (p.IsBaseline
                                || ((context.CategoryPermissions.Any(c => c.CategoryId == u.PermissionCategoryId && c.PermissionId == p.Id)
                                     || context.UserPermissionOverrides.Any(o => o.UserId == u.Id && o.PermissionId == p.Id
                                                                                 && o.Kind == PermissionOverrideKind.Grant))
                                    && !context.UserPermissionOverrides.Any(o => o.UserId == u.Id && o.PermissionId == p.Id
                                                                                 && o.Kind == PermissionOverrideKind.Revoke)))))
            .Select(u => u.Id);
}
