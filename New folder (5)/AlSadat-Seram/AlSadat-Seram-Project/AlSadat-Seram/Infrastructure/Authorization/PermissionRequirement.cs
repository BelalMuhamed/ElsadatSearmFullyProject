using Microsoft.AspNetCore.Authorization;

namespace Infrastructure.Authorization;

/// <summary>
/// A permission policy: passes when the user holds any one of <see cref="Permissions"/> (usually one
/// code; several for a shared read such as the catalog).
/// </summary>
public sealed class PermissionRequirement(params string[] permissions) : IAuthorizationRequirement
{
    /// <summary>The codes, any one of which is enough.</summary>
    public IReadOnlyList<string> Permissions { get; } = permissions;
}
