using System.ComponentModel;

namespace Application.Services.contract.Authorization;

/// <summary>
/// What a request may do (D3, contract M1 §2.7): read per request from the cache, never from the
/// token. Immutable, so the memory cache hands out the same instance.
/// </summary>
/// <param name="SecurityStamp">Compared with the token's <c>stamp</c>; a difference ends the session.</param>
/// <param name="IsActive">False when the account is suspended or deleted.</param>
/// <param name="MustChangePassword">Only the change-password and logout endpoints are open (D17).</param>
/// <param name="IsSuperAdmin">Holds every permission.</param>
/// <param name="Permissions">The effective codes; empty for a super admin or an inactive account.</param>
[ImmutableObject(true)]
public sealed record UserAccess(
    string SecurityStamp,
    bool IsActive,
    bool MustChangePassword,
    bool IsSuperAdmin,
    string[] Permissions)
{
    /// <summary>True when the user may use <paramref name="permissionCode"/>.</summary>
    public bool Has(string permissionCode) =>
        IsActive && (IsSuperAdmin || Array.IndexOf(Permissions, permissionCode) >= 0);
}

/// <summary>
/// Reads a user's <see cref="UserAccess"/> through <c>HybridCache</c> (<c>perm:{userId}</c>, 5 minutes,
/// Redis as L2 when configured, D68). A miss reads the database; nothing ever allows by default.
/// </summary>
public interface IUserAccessService
{
    /// <summary>The user's access, or null when the user doesn't exist.</summary>
    Task<UserAccess?> GetAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets the cached access of these users, so their next request reads the database. Call it
    /// after the change is committed: a change of category, overrides, the category's permissions,
    /// the account's status or its security stamp.
    /// </summary>
    Task InvalidateAsync(IEnumerable<string> userIds, CancellationToken cancellationToken = default);
}
