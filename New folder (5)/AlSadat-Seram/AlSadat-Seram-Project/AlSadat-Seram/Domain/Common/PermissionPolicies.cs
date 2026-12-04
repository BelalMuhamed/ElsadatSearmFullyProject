namespace Domain.Common;

/// <summary>
/// Policies that pass with any one of several permission codes. They are policy names, not
/// permission codes: never put them in the catalog.
/// </summary>
public static class PermissionPolicies
{
    /// <summary><c>GET /api/permission-catalog</c>: screens 11, 12 and 13 all draw the matrix (contract M1 §2.4).</summary>
    public const string CatalogRead = "Policy.PermissionCatalog.Read";

    /// <summary>The codes behind <see cref="CatalogRead"/>.</summary>
    public static readonly string[] CatalogReadCodes =
        [AdminPermissions.UserPermissionsView, AdminPermissions.PermissionCategoriesView];
}
