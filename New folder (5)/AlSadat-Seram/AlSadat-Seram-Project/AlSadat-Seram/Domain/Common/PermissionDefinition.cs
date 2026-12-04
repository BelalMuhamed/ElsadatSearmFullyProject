using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// One filled cell of a screen's row in the permission matrix (contract M1 §1.2). A cell that has
/// no definition means «not meaningful for this screen» and has no <c>Permission</c> row.
/// </summary>
/// <param name="Action">The matrix column.</param>
/// <param name="IsSensitive">Shown with ▲ on screens 12 and 13.</param>
/// <param name="IsBaseline">Held by every user who is not a super admin; can't be revoked or ticked.</param>
/// <param name="SeedCategories">
/// Categories the code is added to the first time the seed creates it; never re-added after an
/// admin removes it.
/// </param>
public sealed record PermissionActionDefinition(
    PermissionAction Action,
    bool IsSensitive = false,
    bool IsBaseline = false,
    IReadOnlyList<SeedPermissionCategory>? SeedCategories = null);

/// <summary>One screen (a row of the matrix), as declared by a module's *Permissions class.</summary>
/// <param name="Code">Immutable identity, <c>Module.Screen</c> (e.g. <c>Admin.Users</c>).</param>
/// <param name="NameAr">Arabic name shown in the matrix.</param>
/// <param name="NameEn">English name shown in the matrix.</param>
/// <param name="SortOrder">Order inside its module.</param>
/// <param name="Actions">The meaningful cells of the row.</param>
public sealed record PermissionScreenDefinition(
    string Code,
    string NameAr,
    string NameEn,
    int SortOrder,
    IReadOnlyList<PermissionActionDefinition> Actions);

/// <summary>One permission, flattened from its screen — what policies and the seed work with.</summary>
/// <param name="Code">Immutable identity, <c>{Screen.Code}.{Action}</c> (e.g. <c>Admin.Users.View</c>).</param>
/// <param name="ScreenCode">The screen it belongs to.</param>
/// <param name="Definition">The cell's flags.</param>
public sealed record PermissionDefinition(string Code, string ScreenCode, PermissionActionDefinition Definition)
{
    /// <summary>The permission code of an action on a screen: <c>{screenCode}.{action}</c>.</summary>
    public static string CodeOf(string screenCode, PermissionAction action) => $"{screenCode}.{action}";
}

/// <summary>
/// One module's screens, as declared by that module's *Permissions class.
/// <see cref="ModuleCode"/> is the immutable identity — see <c>Module.Code</c>.
/// </summary>
public sealed class ModulePermissions
{
    /// <summary>Immutable identity (e.g. <c>Admin</c>).</summary>
    public required string ModuleCode { get; init; }

    /// <summary>Arabic name.</summary>
    public required string NameAr { get; init; }

    /// <summary>English name.</summary>
    public required string NameEn { get; init; }

    /// <summary>Order of the module in the matrix.</summary>
    public int SortOrder { get; init; }

    /// <summary>The module's screens.</summary>
    public required IReadOnlyList<PermissionScreenDefinition> Screens { get; init; }

    /// <summary>Every permission of the module, flattened.</summary>
    public IEnumerable<PermissionDefinition> Permissions =>
        Screens.SelectMany(screen => screen.Actions.Select(action =>
            new PermissionDefinition(PermissionDefinition.CodeOf(screen.Code, action.Action), screen.Code, action)));
}
