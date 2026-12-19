import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { createListQuery } from '../../shared/list/list-query';
import { SrDatePipe, SrNumberPipe } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  Chip,
  Crumb,
  FilterBar,
  FilterDates,
  FilterOption,
  FilterSelect,
  PageHeader,
  Search,
  TabItem,
  Table,
  TableColumn,
  Tabs,
  today,
} from '../../shared/ui';
import { WarehousesService } from '../warehouses/warehouses.service';
import { MyRequests } from './my-requests';
import { TransferRow } from './transfers.models';

type TransfersTab = 'transfers' | 'requests';

/**
 * «التحويلات» — every transfer, newest first (D143: not in the design, on our list pattern), and on
 * a second tab (`?tab=requests`) what I asked other keepers for (D146).
 */
@Component({
  selector: 'sr-transfers-page',
  imports: [
    Button,
    CellDef,
    Chip,
    FilterBar,
    FilterDates,
    FilterSelect,
    MyRequests,
    PageHeader,
    RouterLink,
    Search,
    SrDatePipe,
    SrNumberPipe,
    Table,
    Tabs,
  ],
  templateUrl: './transfers-page.html',
  styleUrl: './transfers-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TransfersPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly warehousesService = inject(WarehousesService);

  /** The open tab, from the URL's query. */
  readonly tab = input<string>();

  protected readonly list = createListQuery<TransferRow>({ path: 'stock-transfers', filters: ['search', 'warehouseId', 'from', 'to'] });

  protected readonly title = $localize`:@@nav.stores.transfers:التحويلات`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.stores:المخازن` }, { label: this.title }];
  protected readonly today = today();
  protected readonly canCreate = computed(() => this.auth.can(InventoryPermissions.transfersCreate));

  protected readonly open = computed<TransfersTab>(() => (this.tab() === 'requests' && this.canCreate() ? 'requests' : 'transfers'));
  protected readonly tabs: readonly TabItem<TransfersTab>[] = [
    { id: 'transfers', label: this.title },
    { id: 'requests', label: $localize`:@@transferRequest.mine:طلباتي` },
  ];

  // Without the names the filter isn't shown; the list works the same.
  private readonly warehouses = rxResource({ stream: () => this.warehousesService.lookup() });
  protected readonly warehouseOptions = computed<readonly FilterOption[]>(() =>
    this.warehouses.hasValue() ? this.warehouses.value().map(({ id, name }) => ({ value: String(id), label: name })) : [],
  );

  protected readonly columns: readonly TableColumn<TransferRow>[] = [
    { key: 'number', header: $localize`:@@journal.col.number:الرقم`, width: '110px' },
    { key: 'date', header: $localize`:@@statement.date:التاريخ`, width: '160px' },
    { key: 'from', header: $localize`:@@transfer.from:من`, value: (row) => row.fromName },
    { key: 'to', header: $localize`:@@transfer.to:إلى`, value: (row) => row.toName },
    { key: 'itemCount', header: $localize`:@@transfers.items:الأصناف`, kind: 'number', width: '90px' },
    { key: 'totalQuantity', header: $localize`:@@transfer.quantity:الكمية`, kind: 'number', width: '100px' },
    { key: 'createdBy', header: $localize`:@@journal.col.createdBy:عمله مين`, value: (row) => row.createdBy ?? '—', width: '160px' },
  ];

  /** The other tab; the list's filters start over. */
  protected openTab(tab: TransfersTab): void {
    void this.router.navigate([], { queryParams: tab === 'requests' ? { tab } : {} });
  }
}
