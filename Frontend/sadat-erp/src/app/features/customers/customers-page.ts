import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { SalesPermissions } from '../../core/permissions/permission-codes';
import { ExportButton } from '../../shared/export';
import { createListQuery } from '../../shared/list/list-query';
import { openNewOnArrival } from '../../shared/list/open-new';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import { countCustomers } from '../../shared/text/counts';
import {
  Button,
  CellDef,
  Chip,
  Crumb,
  FilterBar,
  FilterOption,
  FilterSelect,
  MenuButton,
  MenuItem,
  PageHeader,
  RowKey,
  Search,
  Table,
  TableColumn,
} from '../../shared/ui';
import { CustomerActions } from './customer-actions';
import { CustomerBalance } from './customer-balance';
import { CustomerListItem, customerTypeNames, customerTypes } from './customers.models';
import { CustomersService } from './customers.service';

type ImportAction = 'import' | 'opening-balances';
type RowAction = 'edit' | 'suspend' | 'reactivate';

/**
 * Screen 26 — the customers (M5-S4). The search, filters and page live in the URL (D58); a name opens
 * the customer's file (screen 27). Balances and their filter need `Sales.Customers.ViewBalance`.
 */
@Component({
  selector: 'sr-customers-page',
  imports: [Button, CellDef, Chip, CustomerBalance, ExportButton, FilterBar, FilterSelect, MenuButton, PageHeader, RouterLink, Search, SrNumberPipe, Table],
  templateUrl: './customers-page.html',
  styleUrl: './customers-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomersPage {
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly service = inject(CustomersService);
  private readonly actions = inject(CustomerActions);
  private readonly router = inject(Router);

  protected readonly list = createListQuery<CustomerListItem>({
    path: 'customers',
    filters: ['search', 'type', 'governorateId', 'cityId', 'status', 'balance'],
  });

  protected readonly title = $localize`:@@nav.sales.customers:العملاء`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.sales:المبيعات` }, { label: this.title }];
  protected readonly summary = computed(() => {
    const total = this.list.total();
    return total === null ? '' : countCustomers(this.language.intlLocale(), total);
  });

  protected readonly canCreate = computed(() => this.auth.can(SalesPermissions.customersCreate));
  protected readonly canImport = computed(() => this.auth.can(SalesPermissions.customersImport));
  protected readonly canExport = computed(() => this.auth.can(SalesPermissions.customersExport));
  protected readonly canSeeBalance = computed(() => this.auth.can(SalesPermissions.customersViewBalance));
  private readonly canUpdate = computed(() => this.auth.can(SalesPermissions.customersUpdate));
  private readonly canSuspend = computed(() => this.auth.can(SalesPermissions.customersDeactivate));

  // ---- Filters -------------------------------------------------------------------------------

  protected readonly types = customerTypes;
  protected readonly statuses: readonly FilterOption[] = [
    { value: 'Active', label: $localize`:@@users.active:نشط` },
    { value: 'Suspended', label: $localize`:@@users.suspendedStatus:موقوف` },
  ];
  protected readonly balances: readonly FilterOption[] = [
    { value: 'Owes', label: $localize`:@@customers.filterOwes:عليه` },
    { value: 'Credit', label: $localize`:@@customers.filterCredit:ليه` },
    { value: 'Zero', label: $localize`:@@customers.zero:صفر` },
  ];

  // Without the names the two filters aren't shown; the list works the same.
  private readonly regions = rxResource({ stream: () => this.service.regions() });
  private readonly regionList = computed(() => (this.regions.hasValue() ? this.regions.value() : []));
  protected readonly governorates = computed<readonly FilterOption[]>(() =>
    this.regionList().map((governorate) => ({ value: String(governorate.id), label: governorate.name })),
  );
  /** The picked governorate's cities. */
  protected readonly cities = computed<readonly FilterOption[]>(() => {
    const picked = this.regionList().find((governorate) => String(governorate.id) === this.list.filter('governorateId'));
    return picked?.cities.map((city) => ({ value: String(city.id), label: city.name })) ?? [];
  });

  /** Another governorate: the picked city isn't in it. */
  protected pickGovernorate(governorateId: string | null): void {
    void this.router.navigate([], {
      queryParams: { governorateId, cityId: null, page: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  // ---- The table -----------------------------------------------------------------------------

  protected readonly picked = signal<readonly RowKey[]>([]);
  protected readonly rowName = (row: CustomerListItem) => row.name;
  private readonly balanceColumns = computed<readonly TableColumn<CustomerListItem>[]>(() =>
    this.canSeeBalance() ? [{ key: 'balance', header: $localize`:@@customers.balance:الرصيد المالي`, kind: 'money', width: '150px' }] : [],
  );
  protected readonly columns = computed<readonly TableColumn<CustomerListItem>[]>(() => [
    { key: 'name', header: $localize`:@@customers.name:الاسم` },
    { key: 'type', header: $localize`:@@customers.type:النوع`, value: (row) => customerTypeNames[row.type], width: '90px' },
    { key: 'phone', header: $localize`:@@customers.phone:الموبايل`, kind: 'code', width: '130px' },
    { key: 'city', header: $localize`:@@customers.city:المدينة`, value: (row) => row.cityName ?? '—', width: '140px' },
    ...this.balanceColumns(),
    { key: 'points', header: $localize`:@@products.points:النقاط`, kind: 'number', width: '100px' },
    { key: 'status', header: $localize`:@@users.status:الحالة`, width: '100px' },
    { key: 'actions', header: $localize`:@@users.actions:إجراءات`, hideHeader: true, exportable: false, width: '70px' },
  ]);
  /** The file also has the governorate and the address, which the table leaves out. */
  protected readonly exportColumns = computed<readonly TableColumn<never>[]>(() => {
    const columns = this.columns();
    return [
      ...columns.slice(0, 3),
      { key: 'governorate', header: $localize`:@@customers.governorate:المحافظة` },
      columns[3],
      { key: 'address', header: $localize`:@@customers.address:العنوان` },
      ...columns.slice(4, -1),
    ];
  });

  protected readonly importItems = computed<readonly MenuItem<ImportAction>[]>(() => [
    { id: 'import', label: $localize`:@@customers.importFile:ارفع ملف عملاء` },
    ...(this.canSeeBalance()
      ? [{ id: 'opening-balances' as const, label: $localize`:@@customers.importBalances:أرصدة ونقاط أول التشغيل` }]
      : []),
  ]);

  /** What the user may do on a row; none = no «⋯». */
  protected rowActions(row: CustomerListItem): readonly MenuItem<RowAction>[] {
    const suspend: MenuItem<RowAction> =
      row.status === 'Active'
        ? { id: 'suspend', label: $localize`:@@customers.suspend:أوقف العميل`, danger: true }
        : { id: 'reactivate', label: $localize`:@@customers.reactivate:رجّع العميل` };
    return [
      ...(this.canUpdate() ? [{ id: 'edit' as const, label: $localize`:@@regions.edit:تعديل` }] : []),
      ...(this.canSuspend() ? [suspend] : []),
    ];
  }

  constructor() {
    openNewOnArrival(() => this.canCreate() && this.add());
  }

  protected async add(): Promise<void> {
    if (await this.actions.add()) {
      this.list.reload();
    }
  }

  protected async run(action: RowAction, row: CustomerListItem): Promise<void> {
    const changed = action === 'edit' ? this.actions.edit(row.id) : this.actions[action](row.id, row.name);
    if (await changed) {
      this.list.reload();
    }
  }

  protected openImport(action: ImportAction): void {
    void this.router.navigate(['/sales/customers', action]);
  }
}
