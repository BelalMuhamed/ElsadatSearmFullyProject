using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The Purchases module (contract M5 §1.9, D156): the suppliers now, the purchase documents with M6.
/// «محاسب» starts with every code except deactivating a supplier.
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
        ],
    };
}
