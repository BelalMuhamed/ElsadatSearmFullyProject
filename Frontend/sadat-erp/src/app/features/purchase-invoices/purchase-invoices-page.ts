import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { map, of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { PurchasesPermissions } from '../../core/permissions/permission-codes';
import { ExportButton } from '../../shared/export';
import { createListQuery } from '../../shared/list/list-query';
import { SrWhenPipe, formatMoney, formatNumber } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  Chip,
  Combobox,
  ComboboxOption,
  ComboboxSearch,
  Crumb,
  FilterBar,
  FilterDates,
  FilterOption,
  FilterSelect,
  Kpi,
  MenuButton,
  MenuItem,
  PageHeader,
  RowKey,
  Search,
  Table,
  TableColumn,
  Tone,
  formatDay,
  today,
} from '../../shared/ui';
import { WarehousesService } from '../warehouses/warehouses.service';
import { PurchaseDraftActions } from './purchase-draft-actions';
import { PurchaseInvoiceFilter, PurchaseInvoiceList, PurchaseInvoiceRow } from './purchase-invoices.models';
import { PURCHASE_INVOICES_PATH, PurchaseInvoicesService } from './purchase-invoices.service';

/** A tile above the list: how many invoices are in a status, and their total. */
interface Tile {
  readonly status: PurchaseInvoiceFilter;
  readonly label: string;
  readonly tone: 'ok' | 'warn' | 'bad' | '';
  readonly count: string;
  readonly sub: string;
}

const statusLooks: Readonly<Record<PurchaseInvoiceFilter, { readonly label: string; readonly tone: Tone }>> = {
  Draft: { label: $localize`:@@journal.draft:مسودة`, tone: 'neu' },
  Confirmed: { label: $localize`:@@purchase.confirmed:مؤكدة`, tone: 'ok' },
  CancelPending: { label: $localize`:@@approvals.type.cancel:طلب إلغاء`, tone: 'warn' },
  Cancelled: { label: $localize`:@@purchase.cancelled:ملغاة`, tone: 'bad' },
};

/**
 * Screen 22 — the purchase invoices (M6-S5). The tiles filter by status; the search, filters and page
 * live in the URL (D58) and it opens without a period, so old drafts stay in sight. A draft has no
 * number yet (D164) and is the only one edited or deleted. Confirming, the receipt slip and the
 * return come with their screens (M6-S6, M6-S7; D155).
 */
@Component({
  selector: 'sr-purchase-invoices-page',
  imports: [
    Button,
    CellDef,
    Chip,
    Combobox,
    ExportButton,
    FilterBar,
    FilterDates,
    FilterSelect,
    Kpi,
    MenuButton,
    PageHeader,
    RouterLink,
    Search,
    SrWhenPipe,
    Table,
  ],
  templateUrl: './purchase-invoices-page.html',
  styleUrl: './purchase-invoices-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PurchaseInvoicesPage {
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly invoices = inject(PurchaseInvoicesService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly drafts = inject(PurchaseDraftActions);

  protected readonly path = PURCHASE_INVOICES_PATH;
  protected readonly list = createListQuery<PurchaseInvoiceRow, PurchaseInvoiceList>({
    path: PURCHASE_INVOICES_PATH,
    filters: ['search', 'status', 'supplierId', 'warehouseId', 'from', 'to'],
    pageOf: (result) => result.invoices,
  });

  protected readonly title = $localize`:@@nav.purchases.invoices:فواتير الشراء`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.purchases:المشتريات` }, { label: this.title }];
  protected readonly today = today();

  protected readonly canCreate = computed(() => this.auth.can(PurchasesPermissions.invoicesCreate));
  protected readonly canExport = computed(() => this.auth.can(PurchasesPermissions.invoicesExport));
  protected readonly canUpdate = computed(() => this.auth.can(PurchasesPermissions.invoicesUpdate));
  protected readonly canDelete = computed(() => this.auth.can(PurchasesPermissions.invoicesDelete));

  // ---- The tiles -----------------------------------------------------------------------------

  protected readonly tiles = computed<readonly Tile[]>(() => {
    const summary = this.list.result()?.summary;
    const tile = (status: PurchaseInvoiceFilter, label: string, tone: Tile['tone'], of?: { count: number; total?: number }): Tile => ({
      status,
      label,
      tone,
      count: of ? this.number(of.count) : '—',
      sub: of?.total === undefined ? '' : $localize`:@@purchase.pounds:${this.money(of.total)}:amount: ج.م`,
    });
    return [
      tile('Draft', $localize`:@@purchase.tileDraft:مسودة · لسه متسكّنتش`, '', summary?.draft),
      tile('Confirmed', $localize`:@@purchase.tileConfirmed:مؤكدة ومتسكّنة`, 'ok', summary?.confirmed),
      tile('CancelPending', statusLooks.CancelPending.label, 'warn', summary?.cancelPending),
      tile('Cancelled', statusLooks.Cancelled.label, 'bad', summary?.cancelled),
    ];
  });

  /** A tile turns its filter on, or off when it is on. */
  protected pickTile(status: PurchaseInvoiceFilter): void {
    void this.list.setFilter('status', this.list.filter('status') === status ? null : status);
  }

  // ---- Filters -------------------------------------------------------------------------------

  protected readonly statuses: readonly FilterOption[] = Object.entries(statusLooks).map(([value, { label }]) => ({ value, label }));

  // Without the names the filter isn't shown; the list works the same.
  private readonly warehouses = rxResource({ stream: () => this.warehousesService.lookup() });
  protected readonly warehouseOptions = computed<readonly FilterOption[]>(() =>
    this.warehouses.hasValue() ? this.warehouses.value().map(({ id, name }) => ({ value: String(id), label: name })) : [],
  );

  protected readonly searchSuppliers: ComboboxSearch = (term) =>
    this.invoices.suppliers('Any', term).pipe(map((suppliers) => suppliers.map(({ id, name }) => ({ id, label: name }))));

  /** The supplier in the URL, with their name (read once for a shared link). */
  private readonly supplierInUrl = rxResource({
    params: () => Number(this.list.filter('supplierId')) || null,
    stream: ({ params: id }) =>
      id
        ? this.invoices.suppliers('Any', '', id).pipe(
            map((suppliers): ComboboxOption | null => {
              const found = suppliers.find((supplier) => supplier.id === id);
              return found ? { id, label: found.name } : null;
            }),
          )
        : of(null),
  });
  protected readonly supplier = computed(() => (this.supplierInUrl.hasValue() ? this.supplierInUrl.value() : null));

  protected pickSupplier(option: ComboboxOption | null): void {
    void this.list.setFilter('supplierId', option ? String(option.id) : null);
  }

  // ---- The table -----------------------------------------------------------------------------

  protected readonly picked = signal<readonly RowKey[]>([]);
  protected readonly rowName = (row: PurchaseInvoiceRow) => row.number ?? $localize`:@@purchase.draftOf:مسودة ${row.supplierName}:supplier:`;

  /** The keys are the export's column names too. */
  protected readonly columns: readonly TableColumn<PurchaseInvoiceRow>[] = [
    { key: 'number', header: $localize`:@@journal.col.number:الرقم`, width: '92px' },
    { key: 'supplier', header: $localize`:@@suppliers.name:المورد`, value: (row) => row.supplierName },
    {
      key: 'supplierInvoiceNumber',
      header: $localize`:@@purchase.supplierPaper:فاتورة المورد`,
      kind: 'code',
      value: (row) => row.supplierInvoiceNumber ?? '—',
      width: '108px',
    },
    { key: 'date', header: $localize`:@@journal.date:التاريخ`, width: '112px' },
    { key: 'total', header: $localize`:@@purchase.net:الصافي`, kind: 'money', value: (row) => row.totalAmount, width: '104px' },
    { key: 'warehouses', header: $localize`:@@purchase.receivedIn:اتسكّنت في`, width: '140px' },
    { key: 'status', header: $localize`:@@journal.col.status:الحالة`, width: '92px' },
    { key: 'lastChange', header: $localize`:@@purchase.lastChange:آخر تعديل`, width: '140px' },
    { key: 'actions', header: $localize`:@@users.actions:إجراءات`, hideHeader: true, exportable: false, width: '112px' },
  ];

  protected look(row: PurchaseInvoiceRow): (typeof statusLooks)[PurchaseInvoiceFilter] {
    return statusLooks[row.cancelPending ? 'CancelPending' : row.status];
  }

  protected day(value: string): string {
    return formatDay(this.language.intlLocale(), value);
  }

  /** «مخزن السادات +٢». */
  protected warehousesText(names: readonly string[]): string {
    return names.length > 1 ? `${names[0]} +${this.number(names.length - 1)}` : (names[0] ?? '—');
  }

  protected readonly draftActions: readonly MenuItem<'delete'>[] = [
    { id: 'delete', label: $localize`:@@journal.deleteConfirm:امسح المسودة`, danger: true },
  ];

  protected async remove(row: PurchaseInvoiceRow): Promise<void> {
    if (await this.drafts.remove(row.id, row.supplierName)) {
      this.picked.update((keys) => keys.filter((key) => key !== row.id));
      this.list.reload();
    }
  }

  private number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }

  private money(value: number): string {
    return formatMoney(this.language.intlLocale(), value);
  }
}
