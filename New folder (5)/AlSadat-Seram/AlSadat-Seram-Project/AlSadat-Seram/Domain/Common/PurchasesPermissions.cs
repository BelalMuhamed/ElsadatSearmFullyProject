using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The Purchases module (contract M5 §1.9, D156): the suppliers, and the purchase invoices (contract M6 §1.9, D166);
/// the returns come with M6-S4. «محاسب» starts with every code that isn't sensitive.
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

    /// <summary>The purchase invoices with their prices, and printing them.</summary>
    public const string InvoicesView = "Purchases.Invoices.View";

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
