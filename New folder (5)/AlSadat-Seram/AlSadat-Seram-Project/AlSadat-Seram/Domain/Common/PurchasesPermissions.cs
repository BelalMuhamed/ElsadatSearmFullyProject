using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The Purchases module (contract M5 §1.9, D156): the suppliers, and the purchase invoices and returns (contract M6 §1.9,
/// D166). «محاسب» starts with every code that isn't sensitive.
/// </summary>
public static class PurchasesPermissions
{
    public const string ModuleCode = "Purchases";
    public const string SuppliersScreen = "Purchases.Suppliers";

    /// <summary>The suppliers list and a supplier's file, without any money.</summary>
    public const string SuppliersView = "Purchases.Suppliers.View";

    /// <summary>The suppliers' balances and statements.</summary>
    public const string SuppliersViewBalance = "Purchases.Suppliers.ViewBalance";

    /// <summary>Add a supplier.</summary>
    public const string SuppliersCreate = "Purchases.Suppliers.Create";

    /// <summary>Edit a supplier.</summary>
    public const string SuppliersUpdate = "Purchases.Suppliers.Update";

    /// <summary>Import suppliers, and their opening balances with <see cref="SuppliersViewBalance"/>.</summary>
    public const string SuppliersImport = "Purchases.Suppliers.Import";

    /// <summary>Export the suppliers list and statements.</summary>
    public const string SuppliersExport = "Purchases.Suppliers.Export";

    /// <summary>Deactivate or reactivate a supplier.</summary>
    public const string SuppliersDeactivate = "Purchases.Suppliers.Deactivate";

    public const string InvoicesScreen = "Purchases.Invoices";

    /// <summary>The purchase invoices: supplier, products and quantities, without any amount (D174).</summary>
    public const string InvoicesView = "Purchases.Invoices.View";

    /// <summary>
    /// The purchase prices and totals wherever they are read, returns included, and printing them (D174). Whoever
    /// writes, confirms or decides on a purchase sees them without it: <see cref="PermissionPolicies.PurchasePricesCodes"/>.
    /// </summary>
    public const string InvoicesViewPrices = "Purchases.Invoices.ViewPrices";

    /// <summary>Save a new draft.</summary>
    public const string InvoicesCreate = "Purchases.Invoices.Create";

    /// <summary>Edit a draft, and ask to cancel a confirmed invoice.</summary>
    public const string InvoicesUpdate = "Purchases.Invoices.Update";

    /// <summary>Delete a draft.</summary>
    public const string InvoicesDelete = "Purchases.Invoices.Delete";

    /// <summary>Export the invoices list.</summary>
    public const string InvoicesExport = "Purchases.Invoices.Export";

    /// <summary>Confirm a draft: the stock and the supplier's balance change. No category starts with it.</summary>
    public const string InvoicesConfirm = "Purchases.Invoices.Confirm";

    /// <summary>Cancel a confirmed invoice, or decide a request to. No category starts with it.</summary>
    public const string InvoicesApprove = "Purchases.Invoices.Approve";

    public const string ReturnsScreen = "Purchases.Returns";

    /// <summary>The purchase returns, without any amount (<see cref="InvoicesViewPrices"/>).</summary>
    public const string ReturnsView = "Purchases.Returns.View";

    /// <summary>Prepare a new return.</summary>
    public const string ReturnsCreate = "Purchases.Returns.Create";

    /// <summary>Edit a draft, and ask to cancel a confirmed return.</summary>
    public const string ReturnsUpdate = "Purchases.Returns.Update";

    /// <summary>Delete a draft.</summary>
    public const string ReturnsDelete = "Purchases.Returns.Delete";

    /// <summary>Export the returns list.</summary>
    public const string ReturnsExport = "Purchases.Returns.Export";

    /// <summary>Confirm a return: the goods leave and the supplier's balance drops. No category starts with it.</summary>
    public const string ReturnsConfirm = "Purchases.Returns.Confirm";

    /// <summary>Cancel a confirmed return, or decide a request to. No category starts with it.</summary>
    public const string ReturnsApprove = "Purchases.Returns.Approve";

    private static readonly SeedPermissionCategory[] Accountant = [SeedPermissionCategory.Accountant];

    public static readonly ModulePermissions Module = new()
    {
        ModuleCode = ModuleCode,
        NameAr = "المشتريات",
        NameEn = "Purchases",
        SortOrder = 35,
        Screens =
        [
            new(SuppliersScreen, "الموردين", "Suppliers", 10,
            [
                new(PermissionAction.View, SeedCategories: Accountant),
                new(PermissionAction.ViewBalance, SeedCategories: Accountant),
                new(PermissionAction.Create, SeedCategories: Accountant),
                new(PermissionAction.Update, SeedCategories: Accountant),
                new(PermissionAction.Import, SeedCategories: Accountant),
                new(PermissionAction.Export, SeedCategories: Accountant),
                new(PermissionAction.Deactivate, IsSensitive: true),
            ]),
            new(InvoicesScreen, "فواتير الشراء", "Purchase invoices", 20,
            [
                new(PermissionAction.View, SeedCategories: Accountant),
                new(PermissionAction.ViewPrices, SeedCategories: Accountant),
                new(PermissionAction.Create, SeedCategories: Accountant),
                new(PermissionAction.Update, SeedCategories: Accountant),
                new(PermissionAction.Delete, SeedCategories: Accountant),
                new(PermissionAction.Export, SeedCategories: Accountant),
                new(PermissionAction.Confirm, IsSensitive: true),
                new(PermissionAction.Approve, IsSensitive: true),
            ]),
            new(ReturnsScreen, "مرتجعات الشراء", "Purchase returns", 30,
            [
                new(PermissionAction.View, SeedCategories: Accountant),
                new(PermissionAction.Create, SeedCategories: Accountant),
                new(PermissionAction.Update, SeedCategories: Accountant),
                new(PermissionAction.Delete, SeedCategories: Accountant),
                new(PermissionAction.Export, SeedCategories: Accountant),
                new(PermissionAction.Confirm, IsSensitive: true),
                new(PermissionAction.Approve, IsSensitive: true),
            ]),
        ],
    };
}
