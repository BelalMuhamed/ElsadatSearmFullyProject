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

    /// <summary><c>GET /api/permission-categories</c>: screen 12, and the category filter of the users list (D89).</summary>
    public const string CategoryListRead = "Policy.PermissionCategories.List";

    /// <summary>The codes behind <see cref="CategoryListRead"/>.</summary>
    public static readonly string[] CategoryListReadCodes =
        [AdminPermissions.UsersView, AdminPermissions.PermissionCategoriesView];

    /// <summary><c>GET /api/product-categories</c>: the categories tab and the products screen (contract M4 §2.2).</summary>
    public const string ProductCategoryListRead = "Policy.ProductCategories.List";

    /// <summary>The codes behind <see cref="ProductCategoryListRead"/>.</summary>
    public static readonly string[] ProductCategoryListReadCodes =
        [InventoryPermissions.ProductCategoriesView, InventoryPermissions.ProductsView];
}
