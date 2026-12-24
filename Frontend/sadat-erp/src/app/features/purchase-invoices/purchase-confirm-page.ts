import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom, switchMap, timer } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { LanguageService } from '../../core/i18n/language.service';
import { SrMoneyPipe, SrNumberPipe, formatNumber } from '../../shared/pipes/format.pipes';
import { countUnits, countWarehouses, joined } from '../../shared/text/counts';
import { Button, Card, CellDef, Crumb, InputControl, Note, PageHeader, Skeleton, State, Table, TableColumn, ToastService, formatDay } from '../../shared/ui';
import { conflictCode } from '../company/company.models';
import { WarehousesService } from '../warehouses/warehouses.service';
import { PurchaseConfirmPreview, PurchaseErrors, PurchaseStockChange } from './purchase-invoices.models';
import { PurchaseInvoicesService } from './purchase-invoices.service';
import { Boxes, boxKey, readSplit, wholeIn } from './purchase-receiving';

const LIST = '/purchases/invoices';
/** Wait after the last key in a box before asking for the preview, in milliseconds. */
const PREVIEW_DELAY = 300;

/** A row of «قبل وبعد»: a product in one of the warehouses. */
interface ChangeRow extends PurchaseStockChange {
  readonly key: string;
  readonly warehouse: string;
  readonly code: string;
  readonly name: string;
}

/**
 * Screen 24 — confirming a purchase draft into the warehouses (M6-S6, contract M6 §2.3). Picking a
 * warehouse puts the whole invoice in it; «وزّع على أكتر من مخزن» opens a quantity box per line and
 * warehouse (D169). The server computes the preview, with the confirmation's own rules, and nothing
 * is written before the button. A short delivery is not confirmed: the draft is edited first.
 */
@Component({
  selector: 'sr-purchase-confirm-page',
  imports: [Button, Card, CellDef, InputControl, Note, PageHeader, RouterLink, Skeleton, SrMoneyPipe, SrNumberPipe, State, Table],
  templateUrl: './purchase-confirm-page.html',
  styleUrl: './purchase-confirm-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PurchaseConfirmPage {
  private readonly invoices = inject(PurchaseInvoicesService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly language = inject(LanguageService);
  /** Before to after, in the reading direction. */
  protected readonly arrow = this.language.isRtl ? '←' : '→';
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  /** The route's `:id`. */
  readonly id = input.required<string>();

  private readonly loaded = rxResource({
    params: () => Number(this.id()),
    stream: ({ params }) => this.invoices.get(params),
  });
  private readonly warehousesRead = rxResource({ stream: () => this.warehousesService.lookup() });

  protected readonly invoice = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  /** Those in use; one under a count is there, locked (D127). */
  protected readonly warehouses = computed(() =>
    this.warehousesRead.hasValue() ? this.warehousesRead.value().filter(({ status }) => status !== 'Inactive') : null,
  );
  private readonly openWarehouses = computed(() => (this.warehouses() ?? []).filter(({ status }) => status === 'Active'));
  protected readonly loadError = computed(() => resourceError(this.loaded.error() ?? this.warehousesRead.error()));

  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.purchases:المشتريات` },
    { label: $localize`:@@nav.purchases.invoices:فواتير الشراء`, link: LIST },
    { label: this.invoice()?.number ?? $localize`:@@journal.draft:مسودة`, link: `${LIST}/${this.id()}` },
    { label: $localize`:@@purchase.confirmCrumb:تأكيد` },
  ]);
  protected readonly sub = computed(() => {
    const invoice = this.invoice();
    if (!invoice) {
      return '';
    }
    const units = invoice.lines.reduce((sum, line) => sum + Math.round(line.quantity * 1000), 0) / 1000;
    return [
      invoice.supplier.name,
      invoice.supplierInvoiceNumber && $localize`:@@purchase.paperOf:ورقة المورد ${invoice.supplierInvoiceNumber}:number:`,
      this.day(invoice.date),
      countUnits(this.language.intlLocale(), units),
    ]
      .filter(Boolean)
      .join(' · ');
  });

  // ---- Where the goods go --------------------------------------------------------------------

  /** Reading the invoice again starts over: a saved draft has new lines. */
  protected readonly chosen = linkedSignal<unknown, number | null>({ source: this.invoice, computation: () => null });
  protected readonly splitting = linkedSignal<unknown, boolean>({ source: this.invoice, computation: () => false });
  private readonly boxes = linkedSignal<unknown, Boxes>({ source: this.invoice, computation: () => new Map() });

  protected readonly split = computed(() =>
    readSplit(
      this.invoice()?.lines ?? [],
      this.openWarehouses().map(({ id }) => id),
      this.boxes(),
    ),
  );

  /** The whole invoice in one warehouse. */
  protected choose(warehouseId: number): void {
    this.chosen.set(warehouseId);
    this.boxes.set(wholeIn(this.invoice()?.lines ?? [], warehouseId));
  }

  /** Opens the boxes with what was chosen in them. */
  protected openSplit(): void {
    this.splitting.set(true);
  }

  /** Back to one warehouse, the one chosen before if there was one. */
  protected closeSplit(): void {
    this.splitting.set(false);
    const chosen = this.chosen();
    if (chosen === null) {
      this.boxes.set(new Map());
    } else {
      this.choose(chosen);
    }
  }

  protected boxText(lineId: number, warehouseId: number): string {
    return this.boxes().get(boxKey(lineId, warehouseId)) ?? '';
  }

  /** Built here: with two values the translated attribute wasn't drawn from the template. */
  protected boxLabel(product: string, warehouse: string): string {
    return $localize`:@@purchase.boxLabel:كمية ${product}:product: في ${warehouse}:warehouse:`;
  }

  protected isWrong(lineId: number, warehouseId: number): boolean {
    return this.split().invalid.has(boxKey(lineId, warehouseId));
  }

  protected typed(lineId: number, warehouseId: number, event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.boxes.update((boxes) => new Map(boxes).set(boxKey(lineId, warehouseId), text));
  }

  protected left(lineId: number): number {
    return this.split().left.get(lineId) ?? 0;
  }

  protected leftText(lineId: number): string {
    const left = this.left(lineId);
    const quantity = formatNumber(this.language.intlLocale(), Math.abs(left), 3);
    if (left === 0) {
      return $localize`:@@purchase.allPlaced:اتوزّع كله`;
    }
    return left > 0 ? $localize`:@@purchase.leftOver:فاضل ${quantity}:quantity:` : $localize`:@@purchase.tooMuch:زيادة ${quantity}:quantity:`;
  }

  // ---- What it will do -----------------------------------------------------------------------

  private readonly splitProblem = computed(() => {
    const { invalid, left } = this.split();
    if (invalid.size) {
      return $localize`:@@purchase.splitInvalid:فيه كمية مكتوبة غلط.`;
    }
    return [...left.values()].some((quantity) => quantity < 0) ? $localize`:@@purchase.splitOver:فيه منتج موزّع منه أكتر من كميته في الفاتورة.` : '';
  });

  /** As text, so the same split isn't asked about twice. */
  private readonly asked = computed(() =>
    this.invoice()?.status === 'Draft' && this.warehouses() && !this.splitProblem() ? JSON.stringify(this.split().receipts) : undefined,
  );
  private readonly previewRead = rxResource({
    params: () => {
      const receipts = this.asked();
      return receipts === undefined ? undefined : { id: Number(this.id()), receipts };
    },
    stream: ({ params }) =>
      timer(this.splitting() ? PREVIEW_DELAY : 0).pipe(switchMap(() => this.invoices.confirmPreview(params.id, JSON.parse(params.receipts)))),
  });
  protected readonly previewError = computed(() => resourceError(this.previewRead.error()));
  protected readonly previewing = this.previewRead.isLoading;
  /** The last answer stays, dimmed, while the next one comes. */
  protected readonly preview = linkedSignal<PurchaseConfirmPreview | null, PurchaseConfirmPreview | null>({
    source: () => (this.previewRead.hasValue() ? this.previewRead.value() : null),
    computation: (read, previous) => read ?? previous?.value ?? null,
  });

  protected readonly changes = computed<readonly ChangeRow[]>(() => {
    const products = new Map(this.invoice()?.lines.map((line) => [line.productId, line]));
    return (this.preview()?.warehouses ?? []).flatMap(({ warehouseId, warehouseName, products: changes }) =>
      changes.map((change) => ({
        ...change,
        key: `${warehouseId}:${change.productId}`,
        warehouse: warehouseName,
        code: products.get(change.productId)?.productCode ?? '',
        name: products.get(change.productId)?.productName ?? '',
      })),
    );
  });
  protected readonly changeKey = (row: ChangeRow) => row.key;
  protected readonly columns = computed<readonly TableColumn<ChangeRow>[]>(() => [
    { key: 'name', header: $localize`:@@purchase.product:المنتج` },
    ...(this.names().length > 1
      ? [{ key: 'warehouse', header: $localize`:@@stock.warehouse:المخزن`, value: (row) => row.warehouse, width: '140px' } as TableColumn<ChangeRow>]
      : []),
    { key: 'incoming', header: $localize`:@@purchase.incoming:جاي`, kind: 'number', width: '80px' },
    { key: 'quantity', header: $localize`:@@transfer.quantity:الكمية`, kind: 'number', width: '140px' },
    { key: 'cost', header: $localize`:@@purchase.avgCost:متوسط التكلفة`, kind: 'number', width: '170px' },
  ]);

  /** The warehouses that receive something. */
  protected readonly names = computed(() => (this.preview()?.warehouses ?? []).map(({ warehouseName }) => warehouseName));
  protected readonly keepers = computed(() => {
    const names = [...new Set(this.preview()?.warehouses.flatMap(({ keepers }) => keepers))];
    return names.length
      ? $localize`:@@purchase.keepersNote:هيوصل إشعار بإذن الاستلام لـ ${joined(this.language.intlLocale(), names)}:names: عشان يطابق البضاعة.`
      : '';
  });
  protected readonly duplicate = computed(() => {
    const use = this.preview()?.duplicateOf;
    if (!use) {
      return '';
    }
    const date = this.day(use.date);
    return use.number
      ? $localize`:@@purchase.numberUsed:الرقم ده متسجل لنفس المورد على الفاتورة ${use.number}:number: بتاريخ ${date}:date:. اتأكد إنها مش نفس الورقة.`
      : $localize`:@@purchase.numberUsedDraft:الرقم ده متسجل لنفس المورد على مسودة بتاريخ ${date}:date:. اتأكد إنها مش نفس الورقة.`;
  });

  // ---- Confirming ----------------------------------------------------------------------------

  /** Why the button is locked now; empty = it may be pressed. */
  protected readonly blockedReason = computed(() => {
    const invoice = this.invoice();
    if (invoice && !invoice.actions.canConfirm) {
      return invoice.actions.confirmBlockedReason ?? '';
    }
    const problem = this.splitProblem();
    if (problem) {
      return problem;
    }
    if (!this.split().receipts.length) {
      return $localize`:@@purchase.pickWarehouse:اختار المخزن الأول.`;
    }
    if ([...this.split().left.values()].some((quantity) => quantity > 0)) {
      return $localize`:@@purchase.notAllPlaced:لسه فيه كميات من غير مخزن.`;
    }
    if (this.previewError()) {
      return $localize`:@@purchase.noPreview:مقدرناش نحسب اللي هيحصل، فمينفعش تأكّد.`;
    }
    if (this.previewing() || !this.preview()?.isComplete) {
      return $localize`:@@purchase.computing:بنحسب…`;
    }
    return this.preview()?.warehouses.find(({ blockedReason }) => blockedReason)?.blockedReason ?? '';
  });
  protected readonly confirmLabel = computed(() => {
    const names = this.names();
    if (!names.length || !this.split().receipts.length) {
      return $localize`:@@purchase.confirmReceipt:أكّد الاستلام`;
    }
    const where = names.length === 1 ? names[0] : countWarehouses(this.language.intlLocale(), names.length);
    return $localize`:@@purchase.confirmReceiptIn:أكّد الاستلام في ${where}:warehouse:`;
  });

  protected readonly busy = signal(false);
  protected readonly error = linkedSignal<unknown, ApiError | null>({ source: this.asked, computation: () => null });

  protected async confirm(): Promise<void> {
    const invoice = this.invoice();
    if (!invoice || this.busy() || this.blockedReason()) {
      return;
    }
    this.busy.set(true);
    try {
      const done = await firstValueFrom(this.invoices.confirm(invoice.id, this.split().receipts, invoice.rowVersion));
      this.toast.success($localize`:@@purchase.confirmDone:الفاتورة ${done.number}:number: اتأكدت، والقيد ${done.journalEntryNumber}:entry: اتسجل.`);
      void this.router.navigate([LIST, done.id], { replaceUrl: true });
    } catch (failure: unknown) {
      if (!(failure instanceof ApiError)) {
        throw failure;
      }
      if (failure.code === conflictCode || failure.code === PurchaseErrors.notDraft) {
        this.toast.error($localize`:@@purchase.changedMeanwhile:المسودة اتغيّرت بعد ما فتحتها، فحمّلنا النسخة الجديدة. راجعها واختار المخزن تاني.`);
        this.loaded.reload();
      } else {
        this.error.set(failure);
        this.previewRead.reload();
      }
    } finally {
      this.busy.set(false);
    }
  }

  protected retryPreview(): void {
    this.previewRead.reload();
  }

  protected reload(): void {
    this.loaded.reload();
    this.warehousesRead.reload();
  }

  protected day(value: string): string {
    return formatDay(this.language.intlLocale(), value);
  }
}
