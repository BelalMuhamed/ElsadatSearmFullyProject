import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ApiClient } from '../../core/api/api-client';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { ExportButton } from '../../shared/export';
import { createListQuery } from '../../shared/list/list-query';
import { SrNumberPipe, formatDate, formatNumber } from '../../shared/pipes/format.pipes';
import { countProducts, countWarehouses, counted } from '../../shared/text/counts';
import {
  Button,
  CellDef,
  Crumb,
  FilterBar,
  FilterOption,
  FilterSelect,
  FilterToggle,
  PageHeader,
  RowKey,
  Search,
  Table,
  TableColumn,
  TableNote,
} from '../../shared/ui';
import { WarehousesService } from '../warehouses/warehouses.service';
import { MatrixCell, MatrixRow, MatrixStatus, StockMatrix } from './stock.models';

/** Widths the table needs before it scrolls sideways, in pixels. */
const PRODUCT_WIDTH = 240;
const WAREHOUSE_WIDTH = 130;
const TOTAL_WIDTH = 230;

/**
 * Screen 30 — every product in every working warehouse, coloured against its minimum by the server
 * (M4-S6). The filters and page live in the URL (D58); the search box isn't in the design (D141).
 * A cell opens that product's stock card in that warehouse; a user who can't see products gets
 * plain cells.
 */
@Component({
  selector: 'sr-stock-matrix-page',
  imports: [
    Button,
    CellDef,
    ExportButton,
    FilterBar,
    FilterSelect,
    FilterToggle,
    NgTemplateOutlet,
    PageHeader,
    RouterLink,
    Search,
    SrNumberPipe,
    Table,
    TableNote,
  ],
  templateUrl: './stock-matrix-page.html',
  styleUrl: './stock-matrix-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StockMatrixPage {
  private readonly api = inject(ApiClient);
  private readonly warehousesService = inject(WarehousesService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);

  protected readonly list = createListQuery<MatrixRow, StockMatrix>({
    path: 'stock/matrix',
    filters: ['search', 'categoryId', 'warehouseId', 'belowMin'],
    pageOf: (matrix) => matrix.rows,
  });

  protected readonly title = $localize`:@@stock.title:المخزون في كل المخازن`;
  protected readonly exportTitle = $localize`:@@nav.stores.stock:المخزون`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.stores:المخازن` }, { label: this.exportTitle }];

  protected readonly canExport = computed(() => this.auth.can(InventoryPermissions.stockExport));
  protected readonly canTransfer = computed(() => this.auth.can(InventoryPermissions.transfersCreate));
  protected readonly canOpen = computed(() => this.auth.can(InventoryPermissions.productsView));

  /** When the numbers on screen arrived. */
  private readonly readAt = computed(() => (this.list.result() ? new Date() : null));
  protected readonly sub = computed(() => {
    const about = $localize`:@@stock.sub:اللون محسوب على الحد الأدنى لكل منتج في كل مخزن`;
    const time = formatDate(this.language.intlLocale(), this.readAt(), 'time');
    return time ? `${about} · ${$localize`:@@stock.updated:آخر تحديث ${time}:time:`}` : about;
  });

  /** «٧ منتجات · ٤ مخازن · ١٢ خانة محتاجة نظرة». */
  protected readonly summary = computed(() => {
    const summary = this.list.result()?.summary;
    if (!summary) {
      return '';
    }
    const locale = this.language.intlLocale();
    const attention = counted(locale, summary.attentionCells, {
      zero: $localize`:@@stock.attention.zero:مفيش خانات محتاجة نظرة`,
      one: $localize`:@@stock.attention.one:خانة واحدة محتاجة نظرة`,
      two: $localize`:@@stock.attention.two:خانتين محتاجين نظرة`,
      few: (n) => $localize`:@@stock.attention.few:${n}:count: خانات محتاجة نظرة`,
      other: (n) => $localize`:@@stock.attention.other:${n}:count: خانة محتاجة نظرة`,
    });
    return [countProducts(locale, summary.productCount), countWarehouses(locale, summary.warehouseCount), attention].join(' · ');
  });

  // Without the names a filter isn't shown; the matrix works the same.
  private readonly categories = rxResource({
    stream: () => this.api.get<readonly { readonly id: number; readonly name: string }[]>('lookups/product-categories'),
  });
  private readonly warehouses = rxResource({ stream: () => this.warehousesService.lookup() });
  protected readonly categoryOptions = computed<readonly FilterOption[]>(() =>
    this.categories.hasValue() ? this.categories.value().map(({ id, name }) => ({ value: String(id), label: name })) : [],
  );
  /** The server refuses an inactive warehouse here, so it isn't offered. */
  protected readonly warehouseOptions = computed<readonly FilterOption[]>(() =>
    this.warehouses.hasValue()
      ? this.warehouses
          .value()
          .filter(({ status }) => status !== 'Inactive')
          .map(({ id, name }) => ({ value: String(id), label: name }))
      : [],
  );

  private readonly shown = computed(() => this.list.result()?.warehouses ?? []);
  protected readonly columns = computed<readonly TableColumn<MatrixRow>[]>(() => [
    { key: 'name', header: $localize`:@@products.name:المنتج`, pinned: true },
    ...this.shown().map(({ id, name }) => ({ key: String(id), header: name })),
    { key: 'total', header: $localize`:@@stock.total:الإجمالي · على مجموع الحدود`, width: `${TOTAL_WIDTH}px` },
  ]);
  protected readonly minWidth = computed(() => `${PRODUCT_WIDTH + this.shown().length * WAREHOUSE_WIDTH + TOTAL_WIDTH}px`);
  protected readonly rowKey = (row: MatrixRow): RowKey => row.productId;

  protected readonly legend: readonly MatrixStatus[] = ['Safe', 'Near', 'Critical', 'Out'];
  protected readonly statusNames: Readonly<Record<MatrixStatus, string>> = {
    Safe: $localize`:@@productFile.safe:سليم`,
    Near: $localize`:@@productFile.near:قرّب من الحد`,
    Critical: $localize`:@@stock.critical:حرج · تحت الحد`,
    Out: $localize`:@@productFile.out:نفد`,
    NotStocked: $localize`:@@stock.notStocked:مش متخزّن هنا`,
  };

  protected cellOf(row: MatrixRow, key: string): MatrixCell | null {
    return row.cells.find(({ warehouseId }) => String(warehouseId) === key) ?? null;
  }

  protected minimumText(row: MatrixRow): string {
    return row.minStockPerWarehouse
      ? $localize`:@@stock.minimum:الحد الأدنى ${formatNumber(this.language.intlLocale(), row.minStockPerWarehouse, 3)}:minimum:`
      : $localize`:@@stock.noMinimum:من غير حد أدنى`;
  }

  /** «سليم · الحد ١٦٠ · محتاج تحويل لـ: طنطا». */
  protected totalText({ total }: MatrixRow): string {
    const locale = this.language.intlLocale();
    if (total.status === 'NotStocked') {
      return $localize`:@@stock.nowhere:مش متخزّن في أي مخزن`;
    }
    const parts = [total.status === 'Critical' ? $localize`:@@productFile.critical:حرج` : this.statusNames[total.status]];
    if (total.minTotal) {
      parts.push($localize`:@@stock.totalMinimum:الحد ${formatNumber(locale, total.minTotal, 3)}:minimum:`);
    }
    if (total.hint === 'NeedsPurchase') {
      parts.push($localize`:@@stock.needsPurchase:محتاج شراء`);
    } else if (total.hint === 'Misdistributed') {
      const places = new Intl.ListFormat(locale, { type: 'conjunction' }).format(total.hintWarehouses);
      parts.push($localize`:@@stock.needsTransfer:محتاج تحويل لـ: ${places}:warehouses:`);
    }
    return parts.join(' · ');
  }
}
