import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { createListQuery } from '../../shared/list/list-query';
import { SrDatePipe } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  Chip,
  Crumb,
  FilterBar,
  FilterDates,
  FilterOption,
  FilterSelect,
  ModalService,
  PageHeader,
  Table,
  TableColumn,
  today,
} from '../../shared/ui';
import { WarehousesService } from '../warehouses/warehouses.service';
import { StartCountModal } from './start-count-modal';
import { StartedCount, StockCountRow, countStatuses } from './stock-counts.models';

/** «الجرد» — every stock count, newest first (not in the design, on our list pattern, D128). */
@Component({
  selector: 'sr-stock-counts-page',
  imports: [Button, CellDef, Chip, FilterBar, FilterDates, FilterSelect, PageHeader, RouterLink, SrDatePipe, Table],
  template: `
    <sr-page-header [crumbs]="crumbs" [heading]="title">
      @if (canCreate()) {
        <button srButton variant="primary" type="button" (click)="start()" i18n="@@stockCounts.start">+ ابدأ جرد</button>
      }
    </sr-page-header>

    <sr-filter-bar i18n-label="@@stockCounts.filters" label="فلاتر الجرد">
      @if (warehouseOptions().length) {
        <sr-filter-select
          i18n-label="@@stock.warehouse"
          label="المخزن"
          [options]="warehouseOptions()"
          [value]="list.filter('warehouseId') || null"
          (valueChange)="list.setFilter('warehouseId', $event)"
        />
      }
      <sr-filter-select
        i18n-label="@@stockCounts.status"
        label="الحالة"
        [options]="statusOptions"
        [value]="list.filter('status') || null"
        (valueChange)="list.setFilter('status', $event)"
      />
      <sr-filter-dates
        i18n-label="@@stockCounts.startedAt"
        label="بدأ"
        [maxDate]="today"
        [from]="list.filter('from') || null"
        [to]="list.filter('to') || null"
        (fromChange)="list.setFilter('from', $event)"
        (toChange)="list.setFilter('to', $event)"
      />
    </sr-filter-bar>

    <sr-table
      [caption]="title"
      [columns]="columns()"
      [rows]="list.items()"
      [loading]="list.loading()"
      [error]="list.error()"
      (retry)="list.reload()"
      i18n-errorHeading="@@stockCounts.loadFailed"
      errorHeading="مقدرناش نجيب الجرد"
      i18n-emptyHeading="@@stockCounts.empty"
      emptyHeading="مفيش جرد"
      i18n-emptyMessage="@@stockCounts.emptyHint"
      emptyMessage="ابدأ جرد جديد، أو غيّر الفلاتر."
      [page]="list.page()"
      [pageSize]="list.pageSize()"
      [total]="list.total()"
      (pageChange)="list.setPage($event)"
      (pageSizeChange)="list.setPageSize($event)"
      minWidth="920px"
    >
      <ng-template srCell="number" [srCellOf]="list.items()" let-row>
        <a class="number" [routerLink]="['/stores/count', row.id]"><bdi>{{ row.number }}</bdi></a>
      </ng-template>
      <ng-template srCell="status" [srCellOf]="list.items()" let-row>
        <sr-chip [tone]="statuses[row.status].tone">{{ statuses[row.status].label }}</sr-chip>
      </ng-template>
      <ng-template srCell="startedAt" [srCellOf]="list.items()" let-row>{{ row.startedAt | srDate: 'dateTime' }}</ng-template>
    </sr-table>
  `,
  styleUrl: './stock-count-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StockCountsPage {
  private readonly auth = inject(AuthService);
  private readonly modal = inject(ModalService);
  private readonly router = inject(Router);
  private readonly warehousesService = inject(WarehousesService);

  protected readonly list = createListQuery<StockCountRow>({ path: 'stock-counts', filters: ['warehouseId', 'status', 'from', 'to'] });

  protected readonly title = $localize`:@@nav.stores.count:الجرد`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.stores:المخازن` }, { label: this.title }];
  protected readonly today = today();
  protected readonly canCreate = computed(() => this.auth.can(InventoryPermissions.stockCountsCreate));
  protected readonly statuses = countStatuses;
  protected readonly statusOptions: readonly FilterOption[] = Object.entries(countStatuses).map(([value, { label }]) => ({ value, label }));

  // Without the names the filter isn't shown; the list works the same.
  private readonly warehouses = rxResource({ stream: () => this.warehousesService.lookup() });
  protected readonly warehouseOptions = computed<readonly FilterOption[]>(() =>
    this.warehouses.hasValue() ? this.warehouses.value().map(({ id, name }) => ({ value: String(id), label: name })) : [],
  );

  protected readonly columns = computed<readonly TableColumn<StockCountRow>[]>(() => [
    { key: 'number', header: $localize`:@@journal.col.number:الرقم`, width: '110px' },
    { key: 'warehouseName', header: $localize`:@@stock.warehouse:المخزن` },
    { key: 'status', header: $localize`:@@stockCounts.status:الحالة`, width: '100px' },
    { key: 'startedAt', header: $localize`:@@stockCounts.startedAt:بدأ`, width: '160px' },
    { key: 'startedBy', header: $localize`:@@stockCounts.startedBy:بدأه مين`, value: (row) => row.startedBy ?? '—', width: '160px' },
    { key: 'lineCount', header: $localize`:@@transfers.items:الأصناف`, kind: 'number', width: '90px' },
    { key: 'differenceCount', header: $localize`:@@stockCounts.differences:الفروقات`, kind: 'number', width: '90px' },
    ...(this.auth.can(InventoryPermissions.stockViewCost)
      ? [{ key: 'netDifferenceValue', header: $localize`:@@stockCounts.net:صافي الفرق`, kind: 'money', width: '120px' } as TableColumn<StockCountRow>]
      : []),
  ]);

  protected async start(): Promise<void> {
    const started = await firstValueFrom(this.modal.open<StartedCount>(StartCountModal).closed);
    if (started) {
      await this.router.navigate(['/stores/count', started.id]);
    }
  }
}
