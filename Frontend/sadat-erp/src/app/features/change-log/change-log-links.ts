import { Params } from '@angular/router';
import { AccountingPermissions, AdminPermissions, HrPermissions, InventoryPermissions, LoyaltyPermissions, PurchasesPermissions, SalesPermissions } from '../../core/permissions/permission-codes';
import { ChangeLogLink } from './change-log.models';

/** Where «افتح» goes: the route and its query. */
export interface ChangeLogTarget {
  readonly commands: readonly string[];
  readonly queryParams?: Params;
}

interface Opener {
  /** The page's View permission; without it there is no «افتح». */
  readonly permission: string | null;
  readonly target: (id: string) => ChangeLogTarget;
}

/**
 * The page of each audited entity (D78: the server sends `{ kind, id }`). A module adds its own
 * entities here when it builds their screens; until then their lines have no «افتح».
 */
const openers: Readonly<Record<string, Opener>> = {
  ApplicationUser: { permission: AdminPermissions.userPermissionsView, target: (id) => ({ commands: ['/admin/users', id] }) },
  PermissionCategory: { permission: AdminPermissions.categoriesView, target: (id) => ({ commands: ['/admin/permission-categories'], queryParams: { id } }) },
  Governrate: { permission: AdminPermissions.regionsView, target: (id) => ({ commands: ['/admin/regions'], queryParams: { id } }) },
  City: { permission: AdminPermissions.regionsView, target: () => ({ commands: ['/admin/regions'] }) },
  CompanyProfile: { permission: AdminPermissions.companyProfileView, target: () => ({ commands: ['/admin/company'] }) },
  LeaveType: { permission: AdminPermissions.leaveTypesView, target: () => ({ commands: ['/admin/leave-types'] }) },
  PublicHoliday: { permission: AdminPermissions.leaveTypesView, target: () => ({ commands: ['/admin/leave-types'] }) },
  Department: { permission: HrPermissions.departmentsView, target: () => ({ commands: ['/hr/departments'] }) },
  ChartOfAccounts: { permission: AccountingPermissions.accountsView, target: (id) => ({ commands: ['/accounts/chart'], queryParams: { id } }) },
  JournalEntries: { permission: AccountingPermissions.journalView, target: (id) => ({ commands: ['/accounts/journal', id] }) },
  Products: { permission: InventoryPermissions.productsView, target: (id) => ({ commands: ['/stores/products', id] }) },
  ProductCategory: { permission: InventoryPermissions.productsView, target: () => ({ commands: ['/stores/products'], queryParams: { tab: 'categories' } }) },
  // With the inactive ones, so the line's warehouse is on the page whatever its status.
  Warehouse: { permission: InventoryPermissions.warehousesView, target: () => ({ commands: ['/stores/warehouses'], queryParams: { inactive: 'true' } }) },
  Customer: { permission: SalesPermissions.customersView, target: (id) => ({ commands: ['/sales/customers', id] }) },
  Supplier: { permission: PurchasesPermissions.suppliersView, target: (id) => ({ commands: ['/purchases/suppliers', id] }) },
  PurchaseInvoice: { permission: PurchasesPermissions.invoicesView, target: (id) => ({ commands: ['/purchases/invoices', id] }) },
  Plumber: { permission: LoyaltyPermissions.plumbersView, target: (id) => ({ commands: ['/loyalty/plumbers', id] }) },
  ApprovalRequest: { permission: null, target: () => ({ commands: ['/approvals'] }) },
};

/** The page a line opens, or null: deleted, a screen not built yet, or one the user can't see. */
export function changeLogTarget(link: ChangeLogLink | null, can: (permission: string) => boolean): ChangeLogTarget | null {
  const opener = link ? openers[link.kind] : undefined;
  return link && opener && (opener.permission === null || can(opener.permission)) ? opener.target(link.id) : null;
}
