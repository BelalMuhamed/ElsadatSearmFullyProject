using Domain.Enums;

namespace Domain.Common;

/// <summary>
/// The Inventory module (contract M4 §1.11, D123): products, categories, stock, transfers, counts and
/// warehouses. «أمين مخزن» starts with every code except cost, count approval and warehouse
/// deactivation; «محاسب» starts with every View, the cost and the exports (D128).
/// </summary>
public static class InventoryPermissions
{
    public const string ModuleCode = "Inventory";
    public const string ProductsScreen = "Inventory.Products";
    public const string ProductCategoriesScreen = "Inventory.ProductCategories";
    public const string StockScreen = "Inventory.Stock";
    public const string TransfersScreen = "Inventory.Transfers";
    public const string StockCountsScreen = "Inventory.StockCounts";
    public const string WarehousesScreen = "Inventory.Warehouses";

    /// <summary>The products list and a product's file.</summary>
    public const string ProductsView = "Inventory.Products.View";

    /// <summary>Add a product.</summary>
    public const string ProductsCreate = "Inventory.Products.Create";

    /// <summary>Edit a product's data, price and image, deactivate or reactivate it.</summary>
    public const string ProductsUpdate = "Inventory.Products.Update";

    /// <summary>Import products from Excel.</summary>
    public const string ProductsImport = "Inventory.Products.Import";

    /// <summary>Export the products.</summary>
    public const string ProductsExport = "Inventory.Products.Export";

    /// <summary>The categories tab.</summary>
    public const string ProductCategoriesView = "Inventory.ProductCategories.View";

    /// <summary>Add, edit, deactivate and delete categories.</summary>
    public const string ProductCategoriesManage = "Inventory.ProductCategories.Manage";

    /// <summary>The stock matrix and the item card.</summary>
    public const string StockView = "Inventory.Stock.View";

    /// <summary>See costs and stock values; without it they come back null.</summary>
    public const string StockViewCost = "Inventory.Stock.ViewCost";

    /// <summary>Export the stock matrix and the item card.</summary>
    public const string StockExport = "Inventory.Stock.Export";

    /// <summary>The transfers list and a transfer.</summary>
    public const string TransfersView = "Inventory.Transfers.View";

    /// <summary>Make a transfer out of a warehouse the user keeps, or ask for one out of another (D146).</summary>
    public const string TransfersCreate = "Inventory.Transfers.Create";

    /// <summary>Transfer out of any warehouse at once, and decide the requests of every warehouse (D146).</summary>
    public const string TransfersApprove = "Inventory.Transfers.Approve";

    /// <summary>The stock counts list and a count.</summary>
    public const string StockCountsView = "Inventory.StockCounts.View";

    /// <summary>Start, count and cancel a stock count.</summary>
    public const string StockCountsCreate = "Inventory.StockCounts.Create";

    /// <summary>Approve a stock count (adjustment movements and entry).</summary>
    public const string StockCountsApprove = "Inventory.StockCounts.Approve";

    /// <summary>The warehouses screen.</summary>
    public const string WarehousesView = "Inventory.Warehouses.View";

    /// <summary>Add a warehouse.</summary>
    public const string WarehousesCreate = "Inventory.Warehouses.Create";

    /// <summary>Edit a warehouse (name, keeper, default) and import its opening stock.</summary>
    public const string WarehousesUpdate = "Inventory.Warehouses.Update";

    /// <summary>Deactivate or reactivate a warehouse.</summary>
    public const string WarehousesDeactivate = "Inventory.Warehouses.Deactivate";

    private static readonly SeedPermissionCategory[] Keeper = [SeedPermissionCategory.Storekeeper];
    private static readonly SeedPermissionCategory[] KeeperAndAccountant =
        [SeedPermissionCategory.Storekeeper, SeedPermissionCategory.Accountant];
    private static readonly SeedPermissionCategory[] Accountant = [SeedPermissionCategory.Accountant];

    public static readonly ModulePermissions Module = new()
    {
        ModuleCode = ModuleCode,
        NameAr = "المخازن",
        NameEn = "Inventory",
        SortOrder = 40,
        Screens =
        [
            new(ProductsScreen, "المنتجات", "Products", 10,
            [
                new(PermissionAction.View, SeedCategories: KeeperAndAccountant),
                new(PermissionAction.Create, SeedCategories: Keeper),
                new(PermissionAction.Update, SeedCategories: Keeper),
                new(PermissionAction.Import, SeedCategories: Keeper),
                new(PermissionAction.Export, SeedCategories: KeeperAndAccountant),
            ]),
            new(ProductCategoriesScreen, "التصنيفات", "Categories", 20,
            [
                new(PermissionAction.View, SeedCategories: KeeperAndAccountant),
                new(PermissionAction.Manage, SeedCategories: Keeper),
            ]),
            new(StockScreen, "المخزون", "Stock", 30,
            [
                new(PermissionAction.View, SeedCategories: KeeperAndAccountant),
                new(PermissionAction.ViewCost, SeedCategories: Accountant),
                new(PermissionAction.Export, SeedCategories: KeeperAndAccountant),
            ]),
            new(TransfersScreen, "التحويلات", "Transfers", 40,
            [
                new(PermissionAction.View, SeedCategories: KeeperAndAccountant),
                new(PermissionAction.Create, SeedCategories: Keeper),
                new(PermissionAction.Approve, IsSensitive: true),
            ]),
            new(StockCountsScreen, "الجرد", "Stock counts", 50,
            [
                new(PermissionAction.View, SeedCategories: KeeperAndAccountant),
                new(PermissionAction.Create, SeedCategories: Keeper),
                new(PermissionAction.Approve, IsSensitive: true),
            ]),
            new(WarehousesScreen, "المخازن", "Warehouses", 60,
            [
                new(PermissionAction.View, SeedCategories: KeeperAndAccountant),
                new(PermissionAction.Create, SeedCategories: Keeper),
                new(PermissionAction.Update, SeedCategories: Keeper),
                new(PermissionAction.Deactivate, IsSensitive: true),
            ]),
        ],
    };
}
