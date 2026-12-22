import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { PurchasesPermissions } from '../../core/permissions/permission-codes';
import { ExportButton } from '../../shared/export';
import { createListQuery } from '../../shared/list/list-query';
import { formatMoney } from '../../shared/pipes/format.pipes';
import { countSuppliers } from '../../shared/text/counts';
import {
  Button,
  CellDef,
  Chip,
  Crumb,
  FilterBar,
  FilterOption,
  FilterSelect,
  FilterToggle,
  MenuButton,
  MenuItem,
  PageHeader,
  RowKey,
  Search,
  Table,
  TableColumn,
} from '../../shared/ui';
import { SupplierActions } from './supplier-actions';
import { SupplierBalance } from './supplier-balance';
import { SupplierList, SupplierListItem } from './suppliers.models';
import { SuppliersService } from './suppliers.service';

type ImportAction = 'import' | 'opening-balances';
type RowAction = 'edit' | 'deactivate' | 'activate';

/**
 * Screen 28 — the suppliers (M5-S5). The search, filters and page live in the URL (D58); a name opens
 * the supplier's file (screen 29). Balances, their filter and the total need `Purchases.Suppliers.ViewBalance`.
 */
@Component({
  selector: 'sr-suppliers-page',
  imports: [Button, CellDef, Chip, SupplierBalance, ExportButton, FilterBar, FilterSelect, FilterToggle, MenuButton, PageHeader, RouterLink, Search, Table],
  templateUrl: './suppliers-page.html',
  styleUrl: './suppliers-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SuppliersPage {
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly service = inject(SuppliersService);
  private readonly actions = inject(SupplierActions);
  private readonly router = inject(Router);

  protected readonly list = createListQuery<SupplierListItem, SupplierList>({
    path: 'suppliers',
    filters: ['search', 'governorateId', 'cityId', 'isActive', 'balance'],
    pageOf: (result) => result.suppliers,
  });

  protected readonly title = $localize`:@@nav.purchases.suppliers:الموردين`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.purchases:المشتريات` }, { label: this.title }];
  /** «١٤ مورد · علينا ليهم ٤٨٦٬٢٠٠ ج.م»: every supplier, whatever the filters. */
  protected readonly summary = computed(() => {
    const summary = this.list.result()?.summary;
    if (!summary) {
      return '';
    }
    const locale = this.language.intlLocale();
    const count = countSuppliers(locale, summary.supplierCount);
    return summary.totalPayable === null
      ? count
      : $localize`:@@suppliers.summary:${count}:count: · علينا ليهم ${formatMoney(locale, summary.totalPayable)}:total: ج.م`;
  });

  protected readonly canCreate = computed(() => this.auth.can(PurchasesPermissions.suppliersCreate));
  protected readonly canImport = computed(() => this.auth.can(PurchasesPermissions.suppliersImport));
  protected readonly canExport = computed(() => this.auth.can(PurchasesPermissions.suppliersExport));
  protected readonly canSeeBalance = computed(() => this.auth.can(PurchasesPermissions.suppliersViewBalance));
  private readonly canUpdate = computed(() => this.auth.can(PurchasesPermissions.suppliersUpdate));
  private readonly canDeactivate = computed(() => this.auth.can(PurchasesPermissions.suppliersDeactivate));

  // ---- Filters -------------------------------------------------------------------------------

  protected readonly statuses: readonly FilterOption[] = [
    { value: 'true', label: $localize`:@@users.active:نشط` },
    { value: 'false', label: $localize`:@@users.suspendedStatus:موقوف` },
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
  protected readonly rowName = (row: SupplierListItem) => row.name;
  private readonly balanceColumns = computed<readonly TableColumn<SupplierListItem>[]>(() =>
    this.canSeeBalance() ? [{ key: 'balance', header: $localize`:@@customers.balance:الرصيد المالي`, kind: 'money', width: '150px' }] : [],
  );
  protected readonly columns = computed<readonly TableColumn<SupplierListItem>[]>(() => [
    { key: 'name', header: $localize`:@@suppliers.name:المورد` },
    { key: 'phone', header: $localize`:@@customers.phone:الموبايل`, kind: 'code', width: '130px' },
    { key: 'city', header: $localize`:@@customers.city:المدينة`, value: (row) => row.cityName ?? '—', width: '140px' },
    ...this.balanceColumns(),
    { key: 'isActive', header: $localize`:@@users.status:الحالة`, width: '100px' },
    { key: 'actions', header: $localize`:@@users.actions:إجراءات`, hideHeader: true, exportable: false, width: '70px' },
  ]);
  /** The file also has the governorate and the address, which the table leaves out. */
  protected readonly exportColumns = computed<readonly TableColumn<never>[]>(() => {
    const columns = this.columns();
    return [
      ...columns.slice(0, 2),
      { key: 'governorate', header: $localize`:@@customers.governorate:المحافظة` },
      columns[2],
      { key: 'address', header: $localize`:@@customers.address:العنوان` },
      ...columns.slice(3, -1),
    ];
  });

  protected readonly importItems = computed<readonly MenuItem<ImportAction>[]>(() => [
    { id: 'import', label: $localize`:@@suppliers.importFile:ارفع ملف موردين` },
    ...(this.canSeeBalance()
      ? [{ id: 'opening-balances' as const, label: $localize`:@@suppliers.importBalances:أرصدة أول التشغيل` }]
      : []),
  ]);

  /** What the user may do on a row; none = no «⋯». */
  protected rowActions(row: SupplierListItem): readonly MenuItem<RowAction>[] {
    const change: MenuItem<RowAction> = row.isActive
      ? { id: 'deactivate', label: $localize`:@@suppliers.deactivate:أوقف المورد`, danger: true }
      : { id: 'activate', label: $localize`:@@suppliers.activate:رجّع المورد` };
    return [
      ...(this.canUpdate() ? [{ id: 'edit' as const, label: $localize`:@@regions.edit:تعديل` }] : []),
      ...(this.canDeactivate() ? [change] : []),
    ];
  }

  protected async add(): Promise<void> {
    if (await this.actions.add()) {
      this.list.reload();
    }
  }

  protected async run(action: RowAction, row: SupplierListItem): Promise<void> {
    const changed = action === 'edit' ? this.actions.edit(row.id) : this.actions[action](row.id, row.name);
    if (await changed) {
      this.list.reload();
    }
  }

  protected openImport(action: ImportAction): void {
    void this.router.navigate(['/purchases/suppliers', action]);
  }
}
