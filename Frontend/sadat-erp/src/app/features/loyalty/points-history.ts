import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Params, Router } from '@angular/router';
import { ApiClient } from '../../core/api/api-client';
import { resourceError } from '../../core/api/resource-error';
import { LanguageService } from '../../core/i18n/language.service';
import { SrNumberPipe, formatNumber } from '../../shared/pipes/format.pipes';
import {
  CellDef,
  Chip,
  DEFAULT_PAGE_SIZE,
  FilterDates,
  FilterOption,
  FilterSelect,
  PAGE_SIZES,
  Table,
  TableColumn,
  TableHead,
  firstOfMonth,
  today,
} from '../../shared/ui';
import { PointsEntry, PointsHistoryPage } from './points.models';

const reasons: readonly FilterOption[] = [
  { value: 'OpeningBalance', label: $localize`:@@points.reason.opening:رصيد افتتاحي` },
  { value: 'InvoiceConfirmed', label: $localize`:@@points.reason.invoice:فاتورة بيع` },
  { value: 'InvoiceCancelled', label: $localize`:@@points.reason.cancelled:إلغاء فاتورة` },
];

/**
 * «حركة النقاط» inside a customer's file (the plumber's next): every points entry with its reason,
 * its document and the balance after it, the newest first and pending ones above them. `path` is the
 * owner's endpoint (`customers/7/points`); `from`, `to`, `reason` and `page` live in the URL.
 */
@Component({
  selector: 'sr-points-history',
  imports: [CellDef, Chip, FilterDates, FilterSelect, SrNumberPipe, Table, TableHead],
  template: `
    <sr-table
      i18n-caption="@@points.title"
      caption="حركة النقاط"
      [columns]="columns"
      [rows]="rows()"
      [loading]="loading()"
      [error]="error()"
      (retry)="reload()"
      i18n-errorHeading="@@points.loadFailed"
      errorHeading="مقدرناش نجيب حركة النقاط"
      i18n-emptyHeading="@@points.empty"
      emptyHeading="مفيش حركة نقاط في الفترة دي"
      i18n-emptyMessage="@@points.emptyHint"
      emptyMessage="وسّع الفترة، أو شيل فلتر السبب."
      [page]="page()"
      [pageSize]="pageSize()"
      [total]="history()?.entries?.totalCount ?? null"
      (pageChange)="setPage($event)"
      (pageSizeChange)="setPageSize($event)"
      minWidth="720px"
    >
      <div srTableHead class="head">
        <sr-filter-dates
          i18n-label="@@statement.period"
          label="الفترة"
          [maxDate]="today"
          [from]="from()"
          [to]="to()"
          (fromChange)="set({ from: $event })"
          (toChange)="set({ to: $event })"
        />
        <sr-filter-select i18n-label="@@points.reason" label="السبب" [options]="reasons" [value]="reason()" (valueChange)="set({ reason: $event })" />
      </div>

      <ng-template srCell="reason" [srCellOf]="rows()" let-row>
        {{ row.reasonName }}
        @if (row.status === 'Pending') {
          <sr-chip tone="warn" i18n="@@points.pending">مستنية</sr-chip>
        } @else if (row.status === 'Cancelled') {
          <sr-chip tone="bad" i18n="@@points.cancelled">اتلغت</sr-chip>
        }
      </ng-template>

      <ng-template srCell="points" [srCellOf]="rows()" let-row>
        <b dir="ltr" [class]="row.status !== 'Posted' ? 'faint' : row.points > 0 ? 'pts' : 'bad'">{{ signed(row.points) }}</b>
      </ng-template>

      <ng-template srCell="balanceAfter" [srCellOf]="rows()" let-row>
        @if (row.balanceAfter !== null) {
          {{ row.balanceAfter | srNumber }}
        } @else {
          <span class="faint">—</span>
        }
      </ng-template>
    </sr-table>
  `,
  styles: `
    .head {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 10px;
      padding: 12px 16px;
      border-block-end: 1px solid var(--sr-line);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PointsHistory {
  private readonly api = inject(ApiClient);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });

  readonly path = input.required<string>();

  protected readonly reasons = reasons;
  protected readonly today = today();
  protected readonly to = computed(() => this.query().get('to') || this.today);
  /** The month of «لحد» when there is no «من», so the range is never upside down. */
  protected readonly from = computed(() => this.query().get('from') || firstOfMonth(this.to()));
  protected readonly reason = computed(() => this.query().get('reason'));
  protected readonly page = computed(() => this.number('page') ?? 1);
  protected readonly pageSize = computed(() => {
    const size = this.number('pageSize');
    return size !== null && PAGE_SIZES.includes(size) ? size : DEFAULT_PAGE_SIZE;
  });

  private readonly loaded = rxResource({
    params: () => ({
      path: this.path(),
      query: { from: this.from(), to: this.to(), reason: this.reason(), page: this.page(), pageSize: this.pageSize() },
    }),
    stream: ({ params }) => this.api.get<PointsHistoryPage>(params.path, params.query),
  });
  protected readonly loading = this.loaded.isLoading;
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly history = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly rows = computed(() => this.history()?.entries.items ?? []);

  protected readonly columns: readonly TableColumn<PointsEntry>[] = [
    { key: 'date', header: $localize`:@@statement.date:التاريخ`, kind: 'date', width: '150px' },
    { key: 'reason', header: $localize`:@@points.reason:السبب` },
    { key: 'sourceNumber', header: $localize`:@@stockCard.document:المستند`, kind: 'code', width: '130px' },
    { key: 'note', header: $localize`:@@points.note:ملاحظات`, value: (row) => row.counterpartName ?? row.note ?? '—' },
    { key: 'points', header: $localize`:@@products.points:النقاط`, kind: 'number', width: '100px' },
    { key: 'balanceAfter', header: $localize`:@@points.after:الرصيد بعدها`, kind: 'number', width: '120px' },
  ];

  /** «+٢٢١», «−٤٠». */
  protected signed(points: number): string {
    const amount = formatNumber(this.language.intlLocale(), Math.abs(points), 0);
    return points < 0 ? `−${amount}` : `+${amount}`;
  }

  protected reload(): void {
    this.loaded.reload();
  }

  /** A filter changed: back to page 1. */
  protected set(params: Params): void {
    void this.router.navigate([], { queryParams: { ...params, page: null }, queryParamsHandling: 'merge', replaceUrl: true });
  }

  protected setPage(page: number): void {
    void this.router.navigate([], { queryParams: { page: page > 1 ? page : null }, queryParamsHandling: 'merge', replaceUrl: true });
  }

  protected setPageSize(size: number): void {
    this.set({ pageSize: size === DEFAULT_PAGE_SIZE ? null : size });
  }

  private number(key: string): number | null {
    const value = Number(this.query().get(key));
    return Number.isInteger(value) && value > 0 ? value : null;
  }
}
