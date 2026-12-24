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

    /// <summary><c>GET /api/customers/phone-owner</c>: the add and the edit form (contract M5 §2.1).</summary>
    public const string CustomerWrite = "Policy.Customers.Write";

    /// <summary>The codes behind <see cref="CustomerWrite"/>.</summary>
    public static readonly string[] CustomerWriteCodes = [SalesPermissions.CustomersCreate, SalesPermissions.CustomersUpdate];

    /// <summary><c>GET /api/suppliers/phone-owner</c>: the add and the edit form (contract M5 §2.2).</summary>
    public const string SupplierWrite = "Policy.Suppliers.Write";

    /// <summary>The codes behind <see cref="SupplierWrite"/>.</summary>
    public static readonly string[] SupplierWriteCodes = [PurchasesPermissions.SuppliersCreate, PurchasesPermissions.SuppliersUpdate];

    /// <summary>What the purchase form reads while it is filled in (contract M6 §2.2).</summary>
    public const string PurchaseInvoiceWrite = "Policy.PurchaseInvoices.Write";

    /// <summary>The codes behind <see cref="PurchaseInvoiceWrite"/>.</summary>
    public static readonly string[] PurchaseInvoiceWriteCodes = [PurchasesPermissions.InvoicesCreate, PurchasesPermissions.InvoicesUpdate];

    /// <summary>What the return form reads while it is filled in (contract M6 §2.7).</summary>
    public const string PurchaseReturnWrite = "Policy.PurchaseReturns.Write";

    /// <summary>The codes behind <see cref="PurchaseReturnWrite"/>.</summary>
    public static readonly string[] PurchaseReturnWriteCodes =
        [PurchasesPermissions.ReturnsCreate, PurchasesPermissions.ReturnsUpdate, PurchasesPermissions.ReturnsConfirm];

    /// <summary>Printing a purchase with its prices (contract M6 §1.9, D174).</summary>
    public const string PurchasePrices = "Policy.PurchasePrices";

    /// <summary>
    /// The codes behind <see cref="PurchasePrices"/>, and whoever holds one reads the amounts: the prices permission
    /// itself, or any work on a purchase that can't be done without them.
    /// </summary>
    public static readonly string[] PurchasePricesCodes =
    [
        PurchasesPermissions.InvoicesViewPrices,
        PurchasesPermissions.InvoicesCreate, PurchasesPermissions.InvoicesUpdate,
        PurchasesPermissions.InvoicesConfirm, PurchasesPermissions.InvoicesApprove,
        PurchasesPermissions.ReturnsCreate, PurchasesPermissions.ReturnsUpdate,
        PurchasesPermissions.ReturnsConfirm, PurchasesPermissions.ReturnsApprove
    ];

    /// <summary><c>GET /api/lookups/suppliers</c>: the purchase form and the supplier filters (contract M6 §2.9).</summary>
    public const string SupplierLookup = "Policy.Suppliers.Lookup";

    /// <summary>The codes behind <see cref="SupplierLookup"/>.</summary>
    public static readonly string[] SupplierLookupCodes =
        [PurchasesPermissions.SuppliersView, PurchasesPermissions.InvoicesView, PurchasesPermissions.ReturnsView];

    /// <summary><c>GET /api/plumbers/phone-owner</c>: the add and the edit form (contract M5 §2.3).</summary>
    public const string PlumberWrite = "Policy.Plumbers.Write";

    /// <summary>The codes behind <see cref="PlumberWrite"/>.</summary>
    public static readonly string[] PlumberWriteCodes = [LoyaltyPermissions.PlumbersCreate, LoyaltyPermissions.PlumbersUpdate];
}
