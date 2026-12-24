import { isDevMode } from '@angular/core';
import { Params, Route, Routes } from '@angular/router';
import { authGuard, guestGuard, permissionGuard } from './core/auth/auth.guards';
import { AccountingPermissions, AdminPermissions, InventoryPermissions, LoyaltyPermissions, PurchasesPermissions, SalesPermissions } from './core/permissions/permission-codes';
import { navGroups } from './layout/nav/nav-items';
import { saveBeforeLeavingGuard, unsavedChangesGuard } from './shared/forms/unsaved-changes';
import { defaultFiltersGuard } from './shared/list/list-query';
import { WEEK_DAYS, addDays, firstOfMonth, today } from './shared/ui/date/days';

/** Development-only pages (FE-S1 tokens, FE-S3 components, FE-S4 lists): not present in production builds. */
const devRoutes: Routes = [
  { path: 'dev/tokens', loadComponent: () => import('./features/dev/tokens-page').then((m) => m.TokensPage) },
  { path: 'dev/components', loadComponent: () => import('./features/dev/components-page').then((m) => m.ComponentsPage) },
  { path: 'dev/lists', loadComponent: () => import('./features/dev/lists-page').then((m) => m.ListsPage) },
];

/** The screens built so far, by the Sidebar path whose placeholder they replace. */
const screens: Readonly<Record<string, Route['loadComponent']>> = {
  'admin/permission-categories/new': () => import('./features/categories/new-category-page').then((m) => m.NewCategoryPage),
  'admin/permission-categories': () => import('./features/categories/categories-page').then((m) => m.CategoriesPage),
  'admin/users': () => import('./features/users/users-page').then((m) => m.UsersPage),
  'admin/users/:id': () => import('./features/users/user-permissions-page').then((m) => m.UserPermissionsPage),
  'admin/regions': () => import('./features/regions/regions-page').then((m) => m.RegionsPage),
  'admin/company': () => import('./features/company/company-page').then((m) => m.CompanyPage),
  'admin/regions/import': () => import('./features/regions/regions-import-page').then((m) => m.RegionsImportPage),
  'admin/leave-types': () => import('./features/leave-types/leave-types-page').then((m) => m.LeaveTypesPage),
  'hr/departments': () => import('./features/departments/departments-page').then((m) => m.DepartmentsPage),
  'accounts/journal': () => import('./features/journal/journal-list-page').then((m) => m.JournalListPage),
  'accounts/journal/new': () => import('./features/journal/entry-page').then((m) => m.EntryPage),
  'accounts/journal/:id': () => import('./features/journal/entry-page').then((m) => m.EntryPage),
  'accounts/statement/:id': () => import('./features/accounts/statement-page').then((m) => m.StatementPage),
  'accounts/chart': () => import('./features/accounts/chart-page').then((m) => m.ChartPage),
  'sales/customers': () => import('./features/customers/customers-page').then((m) => m.CustomersPage),
  'sales/customers/import': () => import('./features/customers/customers-import-page').then((m) => m.CustomersImportPage),
  'sales/customers/opening-balances': () => import('./features/customers/opening-balances-page').then((m) => m.OpeningBalancesPage),
  'sales/customers/:id': () => import('./features/customers/customer-file-page').then((m) => m.CustomerFilePage),
  'purchases/invoices': () => import('./features/purchase-invoices/purchase-invoices-page').then((m) => m.PurchaseInvoicesPage),
  'purchases/invoices/new': () => import('./features/purchase-invoices/purchase-form-page').then((m) => m.PurchaseFormPage),
  'purchases/invoices/:id': () => import('./features/purchase-invoices/purchase-details-page').then((m) => m.PurchaseDetailsPage),
  'purchases/invoices/:id/confirm': () => import('./features/purchase-invoices/purchase-confirm-page').then((m) => m.PurchaseConfirmPage),
  'purchases/invoices/:id/receipts/:warehouseId': () => import('./features/purchase-invoices/purchase-receipt-page').then((m) => m.PurchaseReceiptPage),
  'purchases/invoices/:id/edit': () => import('./features/purchase-invoices/purchase-form-page').then((m) => m.PurchaseFormPage),
  'purchases/suppliers': () => import('./features/suppliers/suppliers-page').then((m) => m.SuppliersPage),
  'purchases/suppliers/import': () => import('./features/suppliers/suppliers-import-page').then((m) => m.SuppliersImportPage),
  'purchases/suppliers/opening-balances': () => import('./features/suppliers/supplier-balances-page').then((m) => m.SupplierBalancesPage),
  'purchases/suppliers/:id': () => import('./features/suppliers/supplier-file-page').then((m) => m.SupplierFilePage),
  'loyalty/plumbers': () => import('./features/plumbers/plumbers-page').then((m) => m.PlumbersPage),
  'loyalty/plumbers/import': () => import('./features/plumbers/plumbers-import-page').then((m) => m.PlumbersImportPage),
  'loyalty/plumbers/:id': () => import('./features/plumbers/plumber-file-page').then((m) => m.PlumberFilePage),
  'stores/stock': () => import('./features/stock/stock-matrix-page').then((m) => m.StockMatrixPage),
  'stores/warehouses': () => import('./features/warehouses/warehouses-page').then((m) => m.WarehousesPage),
  'stores/warehouses/:id/opening-stock': () => import('./features/warehouses/opening-stock-page').then((m) => m.OpeningStockPage),
  'stores/transfers': () => import('./features/transfers/transfers-page').then((m) => m.TransfersPage),
  'stores/transfers/new': () => import('./features/transfers/transfer-page').then((m) => m.TransferPage),
  'stores/transfers/:id': () => import('./features/transfers/transfer-details-page').then((m) => m.TransferDetailsPage),
  'stores/count': () => import('./features/stock-counts/stock-counts-page').then((m) => m.StockCountsPage),
  'stores/count/:id': () => import('./features/stock-counts/stock-count-page').then((m) => m.StockCountPage),
  'stores/count/:id/import': () => import('./features/stock-counts/stock-count-import-page').then((m) => m.StockCountImportPage),
  'stores/products': () => import('./features/products/products-page').then((m) => m.ProductsPage),
  'stores/products/import': () => import('./features/products/products-import-page').then((m) => m.ProductsImportPage),
  'stores/products/:id': () => import('./features/products/product-file-page').then((m) => m.ProductFilePage),
  'admin/change-log': () => import('./features/change-log/change-log-page').then((m) => m.ChangeLogPage),
  approvals: () => import('./features/approvals/approvals-page').then((m) => m.ApprovalsPage),
  'me/profile': () => import('./features/me/profile-page').then((m) => m.ProfilePage),
};

/** Screens that hold unsaved work: leaving them asks first, and so does picking another record in the URL's query. */
const guarded: Readonly<Record<string, Partial<Route>>> = {
  'admin/permission-categories': { canDeactivate: [unsavedChangesGuard], runGuardsAndResolvers: 'paramsOrQueryParamsChange' },
  'admin/permission-categories/new': { canDeactivate: [unsavedChangesGuard] },
  'admin/users/:id': { canDeactivate: [unsavedChangesGuard] },
  'admin/regions': { canDeactivate: [unsavedChangesGuard], runGuardsAndResolvers: 'paramsOrQueryParamsChange' },
  'admin/company': { canDeactivate: [unsavedChangesGuard] },
  'admin/leave-types': { canDeactivate: [unsavedChangesGuard], runGuardsAndResolvers: 'paramsOrQueryParamsChange' },
  'hr/departments': { canDeactivate: [unsavedChangesGuard] },
  'stores/products': { canDeactivate: [unsavedChangesGuard], runGuardsAndResolvers: 'paramsOrQueryParamsChange' },
  'stores/transfers/new': { canDeactivate: [unsavedChangesGuard] },
  'stores/count/:id': { canDeactivate: [saveBeforeLeavingGuard] },
  'purchases/invoices/new': { canDeactivate: [unsavedChangesGuard] },
  'purchases/invoices/:id/edit': { canDeactivate: [unsavedChangesGuard] },
  'accounts/journal/new': { canDeactivate: [unsavedChangesGuard] },
  'accounts/journal/:id': { canDeactivate: [unsavedChangesGuard] },
};

/** Lists that open on starting filters when the URL has none (screen 78: the last 7 days). */
const startingFilters: Readonly<Record<string, () => Params>> = {
  'admin/change-log': () => ({ from: addDays(today(), -(WEEK_DAYS - 1)) }),
  // The entries list and the statement open on the current month (D111).
  'accounts/journal': () => ({ from: firstOfMonth(today()) }),
};

const comingSoon = () => import('./features/placeholder/coming-soon-page').then((m) => m.ComingSoonPage);

/** A page under its own name and permission: its screen, or «لسه بتتبني» until its module builds it. */
function page(path: string, label: string, permission?: string): Route {
  return {
    path,
    title: label,
    canActivate: [permissionGuard(permission), ...(startingFilters[path] ? [defaultFiltersGuard(startingFilters[path])] : [])],
    loadComponent: screens[path] ?? comingSoon,
    data: { label },
    ...guarded[path],
  };
}

/** One route per Sidebar item (FE-S2); each module adds its screens to `screens`. */
const navRoutes: Routes = navGroups.flatMap((group) =>
  group.items.length === 0
    ? [{ ...page(group.path, group.label), pathMatch: 'full' as const }]
    : group.items.map((item) => page(`${group.path}/${item.path}`, item.label, item.permission)),
);

export const routes: Routes = [
  {
    path: 'login',
    title: $localize`:@@route.login:تسجيل الدخول`,
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'forgot-password',
    title: $localize`:@@route.forgotPassword:نسيت كلمة المرور`,
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/forgot-password-page').then((m) => m.ForgotPasswordPage),
  },
  {
    path: 'change-password',
    title: $localize`:@@route.changePassword:تغيير كلمة المرور`,
    canActivate: [authGuard],
    loadComponent: () => import('./features/auth/change-password-page').then((m) => m.ChangePasswordPage),
  },
  ...(isDevMode() ? devRoutes : []),
  {
    path: '',
    canActivate: [authGuard],
    canActivateChild: [authGuard],
    loadComponent: () => import('./layout/shell/shell').then((m) => m.Shell),
    children: [
      ...navRoutes,
      page('admin/users/:id', $localize`:@@route.userPermissions:صلاحيات مستخدم`, AdminPermissions.userPermissionsView),
      page('admin/permission-categories/new', $localize`:@@route.newCategory:فئة صلاحيات جديدة`, AdminPermissions.categoriesCreate),
      page('admin/regions/import', $localize`:@@route.regionsImport:استيراد مدن`, AdminPermissions.regionsCreate),
      page('accounts/journal/new', $localize`:@@route.newJournalEntry:قيد يدوي جديد`, AccountingPermissions.journalCreate),
      page('accounts/journal/:id', $localize`:@@route.journalEntry:قيد يومية`, AccountingPermissions.journalView),
      page('accounts/statement/:id', $localize`:@@route.accountStatement:كشف حساب`, AccountingPermissions.accountsView),
      page('sales/customers/import', $localize`:@@route.customersImport:استيراد عملاء`, SalesPermissions.customersImport),
      page('sales/customers/opening-balances', $localize`:@@openingBalances.title:أرصدة ونقاط أول التشغيل`, SalesPermissions.customersImport),
      page('sales/customers/:id', $localize`:@@route.customerFile:ملف العميل`, SalesPermissions.customersView),
      page('purchases/invoices/:id/edit', $localize`:@@route.purchaseEdit:تعديل مسودة شراء`, PurchasesPermissions.invoicesUpdate),
      page('purchases/invoices/:id/confirm', $localize`:@@route.purchaseConfirm:تأكيد واستلام فاتورة شراء`, PurchasesPermissions.invoicesConfirm),
      // No permission: the warehouse's keepers open it too, and the server refuses everyone else (D170).
      page('purchases/invoices/:id/receipts/:warehouseId', $localize`:@@route.purchaseReceipt:إذن استلام`),
      page('purchases/invoices/:id', $localize`:@@route.purchase:فاتورة شراء`, PurchasesPermissions.invoicesView),
      page('purchases/suppliers/import', $localize`:@@route.suppliersImport:استيراد موردين`, PurchasesPermissions.suppliersImport),
      page('purchases/suppliers/opening-balances', $localize`:@@supplierBalances.title:أرصدة الموردين أول التشغيل`, PurchasesPermissions.suppliersImport),
      page('purchases/suppliers/:id', $localize`:@@route.supplierFile:ملف المورد`, PurchasesPermissions.suppliersView),
      page('loyalty/plumbers/import', $localize`:@@plumbersImport.title:استيراد سبّاكين من Excel`, LoyaltyPermissions.plumbersImport),
      page('loyalty/plumbers/:id', $localize`:@@route.plumberFile:ملف السبّاك`, LoyaltyPermissions.plumbersView),
      page('stores/products/import', $localize`:@@route.productsImport:استيراد منتجات`, InventoryPermissions.productsImport),
      page('stores/products/:id', $localize`:@@route.productFile:ملف المنتج`, InventoryPermissions.productsView),
      page('stores/warehouses/:id/opening-stock', $localize`:@@route.openingStock:رصيد افتتاحي`, InventoryPermissions.warehousesUpdate),
      page('stores/transfers/new', $localize`:@@route.newTransfer:تحويل بين مخزنين`, InventoryPermissions.transfersCreate),
      page('stores/transfers/:id', $localize`:@@route.transfer:تحويل`, InventoryPermissions.transfersView),
      page('stores/count/:id', $localize`:@@route.stockCount:جرد`, InventoryPermissions.stockCountsView),
      page('stores/count/:id/import', $localize`:@@stockCount.import:استيراد العدّ من Excel`, InventoryPermissions.stockCountsCreate),
      page('approvals', $localize`:@@route.approvals:مركز الموافقات`),
      page('notifications', $localize`:@@route.notifications:الإشعارات`),
      {
        path: 'forbidden',
        title: $localize`:@@route.forbidden:مش معاك صلاحية`,
        loadComponent: () => import('./features/status/forbidden-page').then((m) => m.ForbiddenPage),
      },
      {
        path: '**',
        title: $localize`:@@route.notFound:الصفحة مش موجودة`,
        loadComponent: () => import('./features/status/not-found-page').then((m) => m.NotFoundPage),
      },
    ],
  },
];
