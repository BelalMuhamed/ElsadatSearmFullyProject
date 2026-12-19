using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The Sales module (contract M5 §1.9, D156): the customers now, the sales documents with M7.
/// «محاسب» starts with every code except suspending a customer, which also closes their login (D157).
/// </summary>
public static class SalesPermissions
{
    public const string ModuleCode = "Sales";
    public const string CustomersScreen = "Sales.Customers";

    /// <summary>The customers list and a customer's file, without any money.</summary>
    public const string CustomersView = "Sales.Customers.View";

    /// <summary>The customers' balances and statements.</summary>
    public const string CustomersViewBalance = "Sales.Customers.ViewBalance";

    /// <summary>Add a customer.</summary>
    public const string CustomersCreate = "Sales.Customers.Create";

    /// <summary>Edit a customer, their phone (login id) included.</summary>
    public const string CustomersUpdate = "Sales.Customers.Update";

    /// <summary>Import customers, and their opening balances with <see cref="CustomersViewBalance"/>.</summary>
    public const string CustomersImport = "Sales.Customers.Import";

    /// <summary>Export the customers list and statements.</summary>
    public const string CustomersExport = "Sales.Customers.Export";

    /// <summary>Suspend or reactivate a customer and their login.</summary>
    public const string CustomersDeactivate = "Sales.Customers.Deactivate";

    private static readonly SeedPermissionCategory[] Accountant = [SeedPermissionCategory.Accountant];

    public static readonly ModulePermissions Module = new()
    {
        ModuleCode = ModuleCode,
        NameAr = "المبيعات",
        NameEn = "Sales",
        SortOrder = 30,
        Screens =
        [
            new(CustomersScreen, "العملاء", "Customers", 10,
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
