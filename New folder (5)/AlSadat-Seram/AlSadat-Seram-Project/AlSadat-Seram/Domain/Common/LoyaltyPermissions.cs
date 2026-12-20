using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The inspections and loyalty module (contract M5 §1.9, D156): the plumbers now, inspections, coupons and
/// payouts with M12. «محاسب» starts with every code except deactivating a plumber, which also closes their login.
/// </summary>
public static class LoyaltyPermissions
{
    public const string ModuleCode = "Loyalty";
    public const string PlumbersScreen = "Loyalty.Plumbers";

    /// <summary>The plumbers list and a plumber's file, points included.</summary>
    public const string PlumbersView = "Loyalty.Plumbers.View";

    /// <summary>Add a plumber.</summary>
    public const string PlumbersCreate = "Loyalty.Plumbers.Create";

    /// <summary>Edit a plumber, and create their login account.</summary>
    public const string PlumbersUpdate = "Loyalty.Plumbers.Update";

    /// <summary>Import plumbers.</summary>
    public const string PlumbersImport = "Loyalty.Plumbers.Import";

    /// <summary>Export the plumbers list.</summary>
    public const string PlumbersExport = "Loyalty.Plumbers.Export";

    /// <summary>Deactivate or reactivate a plumber, and their login if they have one.</summary>
    public const string PlumbersDeactivate = "Loyalty.Plumbers.Deactivate";

    private static readonly SeedPermissionCategory[] Accountant = [SeedPermissionCategory.Accountant];

    public static readonly ModulePermissions Module = new()
    {
        ModuleCode = ModuleCode,
        NameAr = "المعاينات والولاء",
        NameEn = "Inspections and loyalty",
        SortOrder = 45,
        Screens =
        [
            new(PlumbersScreen, "السبّاكين", "Plumbers", 10,
            [
                new(PermissionAction.View, SeedCategories: Accountant),
                new(PermissionAction.Create, SeedCategories: Accountant),
                new(PermissionAction.Update, SeedCategories: Accountant),
                new(PermissionAction.Import, SeedCategories: Accountant),
                new(PermissionAction.Export, SeedCategories: Accountant),
                new(PermissionAction.Deactivate, IsSensitive: true),
            ]),
        ],
    };
}
