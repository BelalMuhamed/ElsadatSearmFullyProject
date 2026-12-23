/**
 * The Sidebar's groups and items (FE-S2), from `Docs/docs/ui/screens/Sidebar.dc.html`. Each item
 * owns one route (`/<group>/<item>`); part 5 points every route at its screen or at the
 * «لسه بتتبني» page.
 *
 * `permission` (D51) is the code that shows the item. Empty = shown to everyone signed in until
 * the item's module defines its code (never invent one here — CLAUDE.md rule 4); the API still
 * refuses what the user may not do.
 */
export interface NavItem {
  /** Path segment(s) under the group, e.g. `invoices` or `invoices/new`. */
  readonly path: string;
  readonly label: string;
  readonly permission?: string;
}

export interface NavGroup {
  /** First URL segment; empty for the home page. */
  readonly path: string;
  readonly label: string;
  /** SVG path (24×24, stroke) from the mockup. */
  readonly icon: string;
  readonly items: readonly NavItem[];
}

/** The full URL of an item. */
export function navUrl(group: NavGroup, item?: NavItem): string {
  return '/' + [group.path, item?.path].filter(Boolean).join('/');
}

export const navGroups: readonly NavGroup[] = [
  {
    path: '',
    label: $localize`:@@nav.home:الرئيسية`,
    icon: 'M3 10.5 12 3l9 7.5V20a1 1 0 0 1-1 1h-5v-6h-6v6H4a1 1 0 0 1-1-1z',
    items: [],
  },
  {
    path: 'me',
    label: $localize`:@@nav.me:مساحتي`,
    icon: 'M12 4a4 4 0 1 1 0 8 4 4 0 0 1 0-8zM4 21c0-4 3.6-6.5 8-6.5s8 2.5 8 6.5',
    items: [
      { path: 'attendance', label: $localize`:@@nav.me.attendance:حضوري` },
      { path: 'leaves', label: $localize`:@@nav.me.leaves:إجازاتي` },
      { path: 'pay', label: $localize`:@@nav.me.pay:مرتبي وقروضي` },
      { path: 'profile', label: $localize`:@@nav.me.profile:ملفي وتفضيلاتي` },
    ],
  },
  {
    path: 'sales',
    label: $localize`:@@nav.sales:المبيعات`,
    icon: 'M5 3h14v18l-3-2-2 2-2-2-2 2-2-2-3 2zM9 8h6M9 12h6',
    items: [
      { path: 'invoices', label: $localize`:@@nav.sales.invoices:فواتير البيع` },
      { path: 'invoices/new', label: $localize`:@@nav.sales.new:فاتورة جديدة` },
      { path: 'returns', label: $localize`:@@nav.sales.returns:مرتجعات البيع` },
      { path: 'customers', label: $localize`:@@nav.sales.customers:العملاء`, permission: 'Sales.Customers.View' },
      { path: 'discounts', label: $localize`:@@nav.sales.discounts:الخصومات العامة` },
    ],
  },
  {
    path: 'purchases',
    label: $localize`:@@nav.purchases:المشتريات`,
    icon: 'M3 4h2l2.4 11h10.2L20 7H6.2M9 18a1.5 1.5 0 1 1 0 3 1.5 1.5 0 0 1 0-3zM17 18a1.5 1.5 0 1 1 0 3 1.5 1.5 0 0 1 0-3z',
    items: [
      { path: 'invoices', label: $localize`:@@nav.purchases.invoices:فواتير الشراء`, permission: 'Purchases.Invoices.View' },
      { path: 'invoices/new', label: $localize`:@@nav.purchases.new:فاتورة شراء جديدة`, permission: 'Purchases.Invoices.Create' },
      { path: 'returns', label: $localize`:@@nav.purchases.returns:مرتجعات الشراء`, permission: 'Purchases.Returns.View' },
      { path: 'suppliers', label: $localize`:@@nav.purchases.suppliers:الموردين`, permission: 'Purchases.Suppliers.View' },
    ],
  },
  {
    path: 'stores',
    label: $localize`:@@nav.stores:المخازن`,
    icon: 'M3 7.5 12 3l9 4.5v9L12 21l-9-4.5zM3 7.5 12 12l9-4.5M12 12v9',
    items: [
      { path: 'stock', label: $localize`:@@nav.stores.stock:المخزون`, permission: 'Inventory.Stock.View' },
      { path: 'products', label: $localize`:@@nav.stores.products:المنتجات`, permission: 'Inventory.Products.View' },
      { path: 'transfers', label: $localize`:@@nav.stores.transfers:التحويلات`, permission: 'Inventory.Transfers.View' },
      { path: 'count', label: $localize`:@@nav.stores.count:الجرد`, permission: 'Inventory.StockCounts.View' },
      { path: 'warehouses', label: $localize`:@@nav.stores.warehouses:المخازن`, permission: 'Inventory.Warehouses.View' },
    ],
  },
  {
    path: 'loyalty',
    label: $localize`:@@nav.loyalty:المعاينات والولاء`,
    icon: 'M12 3a6 6 0 1 1 0 12 6 6 0 0 1 0-12zM8.5 14 7 21l5-3 5 3-1.5-7',
    items: [
      { path: 'inspections', label: $localize`:@@nav.loyalty.inspections:المعاينات` },
      { path: 'point-requests', label: $localize`:@@nav.loyalty.pointRequests:طلبات تحويل النقاط` },
      { path: 'point-transfers', label: $localize`:@@nav.loyalty.pointTransfers:تحويل نقاط بين العملاء` },
      { path: 'plumbers', label: $localize`:@@nav.loyalty.plumbers:السبّاكين`, permission: 'Loyalty.Plumbers.View' },
      { path: 'gifts', label: $localize`:@@nav.loyalty.gifts:مخزون الهدايا` },
      { path: 'gift-settlement', label: $localize`:@@nav.loyalty.settlement:تسوية الهدايا والنجوم` },
      { path: 'warranty', label: $localize`:@@nav.loyalty.warranty:شهادات الضمان` },
      { path: 'coupons', label: $localize`:@@nav.loyalty.coupons:إعدادات الكوبونات`, permission: 'GeneralSettings.Coupons.View' },
    ],
  },
  {
    path: 'reps',
    label: $localize`:@@nav.reps:المناديب`,
    icon: 'M12 21s-7-6.2-7-11.5a7 7 0 0 1 14 0C19 14.8 12 21 12 21zM12 7a2.5 2.5 0 1 1 0 5 2.5 2.5 0 0 1 0-5z',
    items: [
      { path: 'list', label: $localize`:@@nav.reps.list:المناديب` },
      { path: 'treasury', label: $localize`:@@nav.reps.treasury:تأكيدات الخزنة` },
      { path: 'map', label: $localize`:@@nav.reps.map:المناديب على الخريطة` },
      { path: 'commissions', label: $localize`:@@nav.reps.commissions:نسب العمولات` },
    ],
  },
  {
    path: 'accounts',
    label: $localize`:@@nav.accounts:الحسابات`,
    icon: 'M3 7a2 2 0 0 1 2-2h13v4M3 7v11a2 2 0 0 0 2 2h15V9H5a2 2 0 0 1-2-2zM16 13.3a1.2 1.2 0 1 1 0 2.4 1.2 1.2 0 0 1 0-2.4z',
    items: [
      { path: 'receipts', label: $localize`:@@nav.accounts.receipts:سندات القبض` },
      { path: 'payments', label: $localize`:@@nav.accounts.payments:سندات الصرف` },
      { path: 'journal', label: $localize`:@@nav.accounts.journal:القيود اليومية`, permission: 'Accounting.JournalEntries.View' },
      { path: 'chart', label: $localize`:@@nav.accounts.chart:شجرة الحسابات`, permission: 'Accounting.Accounts.View' },
      { path: 'expenses', label: $localize`:@@nav.accounts.expenses:مصروفات الشركة` },
    ],
  },
  {
    path: 'hr',
    label: $localize`:@@nav.hr:الموارد البشرية`,
    icon: 'M9 4.5a3.5 3.5 0 1 1 0 7 3.5 3.5 0 0 1 0-7zM2.5 20c0-3.5 2.9-5.5 6.5-5.5s6.5 2 6.5 5.5M16 4.6a3.5 3.5 0 0 1 0 6.8M18.5 14.8c1.9.7 3 2.4 3 5.2',
    items: [
      { path: 'employees', label: $localize`:@@nav.hr.employees:الموظفين`, permission: 'HR.Employees.View' },
      { path: 'departments', label: $localize`:@@nav.hr.departments:الأقسام`, permission: 'HR.Departments.View' },
      { path: 'attendance', label: $localize`:@@nav.hr.attendance:الحضور` },
      { path: 'leaves', label: $localize`:@@nav.hr.leaves:الإجازات` },
      { path: 'payroll', label: $localize`:@@nav.hr.payroll:المرتبات` },
      { path: 'loans', label: $localize`:@@nav.hr.loans:القروض` },
      { path: 'deductions', label: $localize`:@@nav.hr.deductions:الخصومات` },
    ],
  },
  {
    path: 'reports',
    label: $localize`:@@nav.reports:التقارير`,
    icon: 'M4 20V10M10 20V4M16 20v-7M22 20H2',
    items: [
      { path: 'financial', label: $localize`:@@nav.reports.financial:المالية` },
      { path: 'sales', label: $localize`:@@nav.reports.sales:المبيعات والمخازن` },
      { path: 'loyalty', label: $localize`:@@nav.reports.loyalty:الولاء والمناديب` },
      { path: 'hr', label: $localize`:@@nav.reports.hr:الموارد البشرية` },
      { path: 'saved', label: $localize`:@@nav.reports.saved:تقاريري المحفوظة` },
    ],
  },
  {
    path: 'admin',
    label: $localize`:@@nav.admin:الإدارة`,
    icon: 'M12 3 4 6v6c0 4.5 3.4 8 8 9 4.6-1 8-4.5 8-9V6zM9 12l2 2 4-4',
    items: [
      { path: 'users', label: $localize`:@@nav.admin.users:المستخدمين`, permission: 'Admin.Users.View' },
      { path: 'permission-categories', label: $localize`:@@nav.admin.categories:فئات الصلاحيات`, permission: 'Admin.PermissionCategories.View' },
      { path: 'offers', label: $localize`:@@nav.admin.offers:العروض` },
      { path: 'company', label: $localize`:@@nav.admin.company:بيانات الشركة`, permission: 'Admin.CompanyProfile.View' },
      { path: 'regions', label: $localize`:@@nav.admin.regions:المناطق`, permission: 'Admin.Regions.View' },
      { path: 'leave-types', label: $localize`:@@nav.admin.leaveTypes:الإجازات والعطلات`, permission: 'Admin.LeaveTypes.View' },
      { path: 'change-log', label: $localize`:@@nav.admin.changeLog:سجل التغييرات`, permission: 'Admin.ChangeLog.View' },
    ],
  },
];
