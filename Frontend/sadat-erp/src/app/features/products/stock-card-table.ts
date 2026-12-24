import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AccountingPermissions, InventoryPermissions, PurchasesPermissions } from '../../core/permissions/permission-codes';
import { ExportDialog, ExportRequest } from '../../shared/export';
import { openPdf } from '../../shared/export/open-pdf';
import { SrNumberPipe, formatDate } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  DEFAULT_PAGE_SIZE,
  FilterDates,
  ModalService,
  PAGE_SIZES,
  RowTone,
  Table,
  TableColumn,
  TableHead,
  ToastService,
  firstOfMonth,
  formatDay,
  today,
} from '../../shared/ui';
import { WarehousesService } from '../warehouses/warehouses.service';
import { StockCardDocument, StockCardLine } from './products.models';
import { ProductsService } from './products.service';

/** The key of «رصيد أول المدة», the row the table starts with; movement ids start at 1. */
const OPENING_ROW = 0;

/** A movement, or the opening balance above the first page's movements. */
type CardRow = Pick<StockCardLine, 'id' | 'typeLabel' | 'balance'> & Partial<StockCardLine>;

const PURCHASE = 'PurchaseInvoice';

/** The page of each document a line opens, and who may open it. A module adds its own with its screen. */
const documentPages: Readonly<Record<string, { readonly permission: string; readonly path: string }>> = {
  JournalEntry: { permission: AccountingPermissions.journalView, path: '/accounts/journal' },
  StockTransfer: { permission: InventoryPermissions.transfersView, path: '/stores/transfers' },
  StockCount: { permission: InventoryPermissions.stockCountsView, path: '/stores/count' },
  PurchaseInvoice: { permission: PurchasesPermissions.invoicesView, path: '/purchases/invoices' },
};

/**
 * «كارت الصنف» on screen 32: every movement of a product in one warehouse, oldest first, with the
 * balance after it. Opens on the current month; `from`/`to`/`page` live in the URL. A document
 * whose screen isn't built yet shows its number without a link.
 */
@Component({
  selector: 'sr-stock-card-table',
  imports: [Button, CellDef, FilterDates, RouterLink, SrNumberPipe, Table, TableHead],
  templateUrl: './stock-card-table.html',
  styleUrl: './stock-card-table.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StockCardTable {
  private readonly products = inject(ProductsService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  private readonly warehouses = inject(WarehousesService);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });

  readonly productId = input.required<number>();
  readonly productName = input.required<string>();
  readonly warehouseId = input.required<number>();
  readonly warehouseName = input.required<string>();

  protected readonly today = today();
  protected readonly to = computed(() => this.query().get('to') || this.today);
  /** The month of «لحد» when there is no «من», so the range is never upside down. */
  protected readonly from = computed(() => this.query().get('from') || firstOfMonth(this.to()));
  protected readonly page = computed(() => this.number('page') ?? 1);
  protected readonly pageSize = computed(() => {
    const size = this.number('pageSize');
    return size !== null && PAGE_SIZES.includes(size) ? size : DEFAULT_PAGE_SIZE;
  });
  private readonly scope = computed(() => ({ productId: this.productId(), warehouseId: this.warehouseId(), from: this.from(), to: this.to() }));

  private readonly loaded = rxResource({
    params: () => ({ ...this.scope(), page: this.page(), pageSize: this.pageSize() }),
    stream: ({ params }) => this.products.card(params),
  });
  protected readonly loading = this.loaded.isLoading;
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly card = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));

  protected readonly rows = computed<readonly CardRow[]>(() => {
    const card = this.card();
    if (!card) {
      return [];
    }
    const opening: CardRow = { id: OPENING_ROW, typeLabel: $localize`:@@stockCard.opening:رصيد أول المدة`, balance: card.openingBalance };
    return card.lines.page === 1 ? [opening, ...card.lines.items] : card.lines.items;
  });
  /** Asked only when there is a purchase the user can't open: the warehouse's keeper opens its slip instead (D170). */
  private readonly keeps = rxResource({
    params: () =>
      !this.auth.can(PurchasesPermissions.invoicesView) && this.rows().some((row) => row.document?.kind === PURCHASE) ? this.warehouseId() : undefined,
    stream: ({ params: id }) => this.warehouses.lookup().pipe(map((all) => all.some((warehouse) => warehouse.id === id && warehouse.isMine))),
  });

  protected readonly rowTone = (row: CardRow): RowTone => (row.id === OPENING_ROW ? 'grp' : '');

  protected readonly canExport = computed(() => this.auth.can(InventoryPermissions.stockExport));
  protected readonly printing = signal(false);

  protected readonly title = computed(() => $localize`:@@stockCard.title:كارت الصنف · ${this.warehouseName()}:warehouse:`);
  protected readonly columns = computed<readonly TableColumn<CardRow>[]>(() => [
    { key: 'occurredAt', header: $localize`:@@statement.date:التاريخ`, width: '130px' },
    { key: 'type', header: $localize`:@@stockCard.movement:الحركة`, value: (row) => row.typeLabel },
    { key: 'document', header: $localize`:@@stockCard.document:المستند`, width: '120px' },
    { key: 'in', header: $localize`:@@stockCard.in:وارد`, kind: 'number', width: '90px' },
    { key: 'out', header: $localize`:@@stockCard.out:صادر`, kind: 'number', width: '90px' },
    { key: 'balance', header: $localize`:@@products.quantity:الرصيد`, kind: 'number', width: '100px' },
    ...(this.auth.can(InventoryPermissions.stockViewCost)
      ? [{ key: 'unitCost', header: $localize`:@@stockCard.unitCost:تكلفة الوحدة`, kind: 'money', width: '110px' } as TableColumn<CardRow>]
      : []),
    { key: 'by', header: $localize`:@@stockCard.by:مين`, value: (row) => row.by ?? '—', width: '150px' },
  ]);

  protected isOpening(row: CardRow): boolean {
    return row.id === OPENING_ROW;
  }

  protected date(row: CardRow): string {
    const locale = this.language.intlLocale();
    return row.occurredAt ? formatDate(locale, row.occurredAt, 'short') : formatDay(locale, this.from(), { day: 'numeric', month: 'long' });
  }

  /** The document's route, or null: not built yet, or not allowed. */
  protected route(document: StockCardDocument | null | undefined): readonly (string | number)[] | null {
    const page = document ? documentPages[document.kind] : undefined;
    if (!document || !page) {
      return null;
    }
    if (this.auth.can(page.permission)) {
      return [page.path, document.id];
    }
    return document.kind === PURCHASE && this.keeps.hasValue() && this.keeps.value()
      ? [page.path, document.id, 'receipts', this.warehouseId()]
      : null;
  }

  protected reload(): void {
    this.loaded.reload();
  }

  protected setDate(key: 'from' | 'to', day: string | null): void {
    this.navigate({ [key]: day, page: null });
  }

  protected setPage(page: number): void {
    this.navigate({ page: page > 1 ? page : null });
  }

  protected setPageSize(size: number): void {
    this.navigate({ pageSize: size === DEFAULT_PAGE_SIZE ? null : size, page: null });
  }

  protected export(): void {
    const total = this.card()?.lines.totalCount;
    if (total === undefined) {
      return;
    }
    const { productId, warehouseId, from, to } = this.scope();
    const request: ExportRequest = {
      title: `${this.title()} · ${this.productName()}`,
      path: 'stock/card/export',
      fileNamePrefix: 'stock-card',
      columns: this.columns() as readonly TableColumn<never>[],
      filters: { productId: String(productId), warehouseId: String(warehouseId), from, to },
      page: 1,
      pageSize: total,
      pageCount: total,
      total,
      selection: [],
      whole: true,
    };
    this.modal.open<boolean, ExportRequest>(ExportDialog, { data: request });
  }

  protected async print(): Promise<void> {
    if (this.printing()) {
      return;
    }
    this.printing.set(true);
    try {
      await openPdf(this.document, this.products.printCard(this.scope()));
    } catch (failure: unknown) {
      if (!(failure instanceof ApiError)) {
        throw failure;
      }
      this.toast.error(failure.message);
    } finally {
      this.printing.set(false);
    }
  }

  private number(key: string): number | null {
    const value = Number(this.query().get(key));
    return Number.isInteger(value) && value > 0 ? value : null;
  }

  private navigate(queryParams: Params): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge', replaceUrl: true });
  }
}
