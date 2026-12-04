using Application.Services.contract.Authorization;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Authorization;

/// <summary>What the caller may hand out (D65): only what they hold themselves; the super admin, everything.</summary>
internal static class CallerPermissions
{
    /// <summary>The permission ids the caller holds; null for the super admin (everything).</summary>
    public static async Task<HashSet<int>?> HeldIdsAsync(AppDbContext context, UserAccess access, CancellationToken ct)
    {
        if (access.IsSuperAdmin)
            return null;

        var codes = access.Permissions;
        return (await context.Permissions
                .Where(p => codes.Contains(p.Code))
                .Select(p => p.Id)
                .ToListAsync(ct))
            .ToHashSet();
    }

    /// <summary>True when every one of <paramref name="permissionIds"/> is held (always for the super admin).</summary>
    public static bool HoldsAll(HashSet<int>? held, IEnumerable<int> permissionIds) =>
        held is null || permissionIds.All(held.Contains);
}
