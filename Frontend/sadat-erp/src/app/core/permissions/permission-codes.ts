/**
 * The permission codes the screens ask about, as the backend's catalog writes them
 * (`Domain/Common/AdminPermissions.cs`). A module adds its own here when its screens are built;
 * never invent one (CLAUDE.md rule 4).
 */
export const AdminPermissions = {
  usersView: 'Admin.Users.View',
  /** Changing a user's category. */
  usersUpdate: 'Admin.Users.Update',
  /** Suspending, reactivating, ending sessions. */
  usersDelete: 'Admin.Users.Delete',
  usersExport: 'Admin.Users.Export',
  userPermissionsView: 'Admin.UserPermissions.View',
  userPermissionsUpdate: 'Admin.UserPermissions.Update',
  categoriesView: 'Admin.PermissionCategories.View',
  categoriesCreate: 'Admin.PermissionCategories.Create',
  categoriesUpdate: 'Admin.PermissionCategories.Update',
  categoriesDelete: 'Admin.PermissionCategories.Delete',
  /** Temporary passwords. */
  passwordResetsApprove: 'Admin.PasswordResets.Approve',
  // M2 — settings (contract M2 §1.8)
  companyProfileView: 'Admin.CompanyProfile.View',
  companyProfileUpdate: 'Admin.CompanyProfile.Update',
  regionsView: 'Admin.Regions.View',
  /** Adding governorates and cities, and the import. */
  regionsCreate: 'Admin.Regions.Create',
  /** Renaming, stopping and restarting. */
  regionsUpdate: 'Admin.Regions.Update',
  regionsDelete: 'Admin.Regions.Delete',
  /** Leave types and public holidays: one screen (77). */
  leaveTypesView: 'Admin.LeaveTypes.View',
  leaveTypesCreate: 'Admin.LeaveTypes.Create',
  leaveTypesUpdate: 'Admin.LeaveTypes.Update',
  leaveTypesDelete: 'Admin.LeaveTypes.Delete',
  changeLogView: 'Admin.ChangeLog.View',
  changeLogExport: 'Admin.ChangeLog.Export',
} as const;

/** Accounting codes (`Domain/Common/AccountingPermissions.cs`, D109). */
export const AccountingPermissions = {
  accountsView: 'Accounting.Accounts.View',
  /** Adding a sub-account. */
  accountsCreate: 'Accounting.Accounts.Create',
  /** Renaming, stopping and restarting. */
  accountsUpdate: 'Accounting.Accounts.Update',
  accountsExport: 'Accounting.Accounts.Export',
  journalView: 'Accounting.JournalEntries.View',
  /** Adding, editing and deleting drafts. */
  journalCreate: 'Accounting.JournalEntries.Create',
  journalPost: 'Accounting.JournalEntries.Post',
  /** Sensitive (▲): reversing a posted manual entry with a reason (D110). */
  journalReverse: 'Accounting.JournalEntries.Reverse',
  journalExport: 'Accounting.JournalEntries.Export',
} as const;

/** Inventory codes the screens built so far ask about (`Domain/Common/InventoryPermissions.cs`, D123). */
export const InventoryPermissions = {
  productsView: 'Inventory.Products.View',
  productsCreate: 'Inventory.Products.Create',
  /** Details, price, image, stopping and restarting. */
  productsUpdate: 'Inventory.Products.Update',
  productsImport: 'Inventory.Products.Import',
  productsExport: 'Inventory.Products.Export',
  /** Adding, renaming, stopping and deleting product categories. */
  productCategoriesManage: 'Inventory.ProductCategories.Manage',
  /** The stock matrix and the stock card. */
  stockView: 'Inventory.Stock.View',
  /** Without it the server sends every cost as null. */
  stockViewCost: 'Inventory.Stock.ViewCost',
  stockExport: 'Inventory.Stock.Export',
  /** The transfers and their printed slip. */
  transfersView: 'Inventory.Transfers.View',
  /** Moving goods out of my warehouse, or asking for them out of another (D146). */
  transfersCreate: 'Inventory.Transfers.Create',
  /** Sensitive (▲): moving out of any warehouse at once, and answering every request. */
  transfersApprove: 'Inventory.Transfers.Approve',
  stockCountsView: 'Inventory.StockCounts.View',
  /** Starting, filling in and cancelling the counts of the warehouses I keep (D151). */
  stockCountsCreate: 'Inventory.StockCounts.Create',
  /** Sensitive (▲): approving any count, and counting any warehouse. */
  stockCountsApprove: 'Inventory.StockCounts.Approve',
  warehousesView: 'Inventory.Warehouses.View',
  warehousesCreate: 'Inventory.Warehouses.Create',
  /** Names, keeper, default, and the opening stock. */
  warehousesUpdate: 'Inventory.Warehouses.Update',
  /** Deactivating and activating. */
  warehousesDeactivate: 'Inventory.Warehouses.Deactivate',
} as const;

/** Sales codes the screens built so far ask about (`Domain/Common/SalesPermissions.cs`, D156). */
export const SalesPermissions = {
  /** The list and the file, without any money. */
  customersView: 'Sales.Customers.View',
  /** Balances, statements, and the opening balances with `customersImport`. */
  customersViewBalance: 'Sales.Customers.ViewBalance',
  customersCreate: 'Sales.Customers.Create',
  customersUpdate: 'Sales.Customers.Update',
  customersImport: 'Sales.Customers.Import',
  customersExport: 'Sales.Customers.Export',
  /** Sensitive (▲): suspending and reactivating a customer and their login (D157). */
  customersDeactivate: 'Sales.Customers.Deactivate',
} as const;

/** Purchases codes the screens built so far ask about (`Domain/Common/PurchasesPermissions.cs`, D156, D166). */
export const PurchasesPermissions = {
  /** The list and the file, without any money. */
  suppliersView: 'Purchases.Suppliers.View',
  /** Balances, statements, and the opening balances with `suppliersImport`. */
  suppliersViewBalance: 'Purchases.Suppliers.ViewBalance',
  suppliersCreate: 'Purchases.Suppliers.Create',
  suppliersUpdate: 'Purchases.Suppliers.Update',
  suppliersImport: 'Purchases.Suppliers.Import',
  suppliersExport: 'Purchases.Suppliers.Export',
  /** Sensitive (▲): deactivating and activating. */
  suppliersDeactivate: 'Purchases.Suppliers.Deactivate',
  /** The list and the details, without any price (D174). */
  invoicesView: 'Purchases.Invoices.View',
  /** Every purchase amount; whoever writes, confirms or approves sees them anyway (`purchasePriceCodes`). */
  invoicesViewPrices: 'Purchases.Invoices.ViewPrices',
  invoicesCreate: 'Purchases.Invoices.Create',
  invoicesUpdate: 'Purchases.Invoices.Update',
  /** Drafts only. */
  invoicesDelete: 'Purchases.Invoices.Delete',
  invoicesExport: 'Purchases.Invoices.Export',
  /** Sensitive (▲): receiving the goods into the warehouses and posting the entry (D166). */
  invoicesConfirm: 'Purchases.Invoices.Confirm',
  /** Sensitive (▲): cancelling a confirmed invoice at once, and answering the cancel requests. */
  invoicesApprove: 'Purchases.Invoices.Approve',
  returnsCreate: 'Purchases.Returns.Create',
  returnsUpdate: 'Purchases.Returns.Update',
  /** Sensitive (▲). */
  returnsConfirm: 'Purchases.Returns.Confirm',
  /** Sensitive (▲). */
  returnsApprove: 'Purchases.Returns.Approve',
} as const;

/** Any of these shows purchase prices (D174, the server's `PurchasePricesCodes`); without them the server sends null. */
export const purchasePriceCodes: readonly string[] = [
  PurchasesPermissions.invoicesViewPrices,
  PurchasesPermissions.invoicesCreate,
  PurchasesPermissions.invoicesUpdate,
  PurchasesPermissions.invoicesConfirm,
  PurchasesPermissions.invoicesApprove,
  PurchasesPermissions.returnsCreate,
  PurchasesPermissions.returnsUpdate,
  PurchasesPermissions.returnsConfirm,
  PurchasesPermissions.returnsApprove,
];

/** Loyalty codes the screens built so far ask about (`Domain/Common/LoyaltyPermissions.cs`, D156). */
export const LoyaltyPermissions = {
  /** The list and the file, points included. */
  plumbersView: 'Loyalty.Plumbers.View',
  plumbersCreate: 'Loyalty.Plumbers.Create',
  /** Editing, and making their login accounts. */
  plumbersUpdate: 'Loyalty.Plumbers.Update',
  plumbersImport: 'Loyalty.Plumbers.Import',
  plumbersExport: 'Loyalty.Plumbers.Export',
  /** Sensitive (▲): deactivating and activating, with their login. */
  plumbersDeactivate: 'Loyalty.Plumbers.Deactivate',
} as const;

/** HR codes the screens built so far ask about (`Domain/Common/DepartmentPermissions.cs`, D100). */
export const HrPermissions = {
  departmentsView: 'HR.Departments.View',
  departmentsCreate: 'HR.Departments.Create',
  /** Renaming, stopping and restarting. */
  departmentsUpdate: 'HR.Departments.Update',
  departmentsDelete: 'HR.Departments.Delete',
} as const;
