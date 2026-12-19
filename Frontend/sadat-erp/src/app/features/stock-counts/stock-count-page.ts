import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { firstValueFrom, map } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AccountingPermissions, InventoryPermissions } from '../../core/permissions/permission-codes';
import { ExportDialog, ExportRequest } from '../../shared/export';
import { openPdf } from '../../shared/export/open-pdf';
import { SavesBeforeLeaving } from '../../shared/forms/unsaved-changes';
import { SrNumberPipe, formatMoney, formatNumber, formatWhen } from '../../shared/pipes/format.pipes';
import { countItems, countUnits, joined } from '../../shared/text/counts';
import {
  Button,
  Card,
  CellDef,
  Chip,
  Combobox,
  ComboboxOption,
  ComboboxSearch,
  ConfirmOptions,
  ConfirmService,
  Crumb,
  FilterToggle,
  InputControl,
  Kpi,
  ModalService,
  Note,
  PageHeader,
  RowTone,
  Skeleton,
  State,
  Table,
  TableColumn,
  TableHead,
  ToastService,
} from '../../shared/ui';
import { SheetRow, differenceOf, isDirty, isInvalid, merge, rowOf, toSave, totalsOf, valueOf } from './count-sheet';
import { StockCount, countStatuses, countTextMaxLength } from './stock-counts.models';
import { StockCountsService } from './stock-counts.service';

/** Between leaving a box and saving, so quick lines go together (the API takes 100 requests a minute). */
const SAVE_DELAY = 1000;
/** With more products than this, the missing notes are counted instead of named. */
const NAMED_MAX = 3;
/** Answers that mean the count isn't what the screen shows any more: closed, gone, or not mine. */
const STALE: readonly number[] = [403, 404, 409];

/**
 * Screen 34 — a stock count. Differences and totals follow the typing; a quantity is saved by
 * itself after leaving its box (D152). The keepers of the warehouse fill it in (D151); a holder of
 * `Inventory.StockCounts.Approve` approves it once every line is counted. Read-only afterwards.
 */
@Component({
  selector: 'sr-stock-count-page',
  imports: [
    Button,
    Card,
    CellDef,
    Chip,
    Combobox,
    FilterToggle,
    InputControl,
    Kpi,
    Note,
    PageHeader,
    RouterLink,
    Skeleton,
    SrNumberPipe,
    State,
    Table,
    TableHead,
  ],
  templateUrl: './stock-count-page.html',
  styleUrl: './stock-count-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StockCountPage implements SavesBeforeLeaving {
  private readonly service = inject(StockCountsService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly confirm = inject(ConfirmService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** The route's `:id`. */
  readonly id = input.required<string>();
  private readonly countId = computed(() => Number(this.id()));

  private readonly loaded = rxResource({ params: () => this.countId(), stream: ({ params }) => this.service.get(params) });
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly count = linkedSignal<StockCount | null>(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly rows = linkedSignal<readonly SheetRow[]>(() =>
    this.loaded.hasValue() ? this.loaded.value().lines.map((line) => rowOf(line, this.language.intlLocale())) : [],
  );

  protected readonly statuses = countStatuses;
  protected readonly noteMaxLength = countTextMaxLength;
  protected readonly seesCost = computed(() => this.auth.can(InventoryPermissions.stockViewCost));
  private readonly canApprove = computed(() => this.auth.can(InventoryPermissions.stockCountsApprove));
  protected readonly canOpenEntry = computed(() => this.auth.can(AccountingPermissions.journalView));

  // ---- The top -----------------------------------------------------------------------------------

  protected readonly heading = computed(() => {
    const count = this.count();
    return count ? $localize`:@@stockCount.heading:جرد ${count.warehouseName}:warehouse:` : $localize`:@@route.stockCount:جرد`;
  });
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.stores:المخازن` },
    { label: $localize`:@@nav.stores.count:الجرد`, link: '/stores/count' },
    { label: this.count()?.number ?? $localize`:@@route.stockCount:جرد` },
  ]);
  protected readonly sub = computed(() => {
    const count = this.count();
    return count
      ? $localize`:@@stockCount.sub:بدأه ${count.startedBy ?? '—'}:user: ${this.when(count.startedAt)}:when: · الدفتري زي ما كان وقت البدء`
      : '';
  });
  protected readonly progress = computed(() => {
    const counted = this.number(this.totals().counted);
    const total = this.number(this.rows().length);
    return $localize`:@@stockCount.progress:جاري · ${counted}:counted: من ${total}:total: اتعدّوا`;
  });

  // ---- Totals ------------------------------------------------------------------------------------

  protected readonly totals = computed(() => totalsOf(this.rows()));

  /** «صنفين · ٧ قطع». */
  protected amount(items: number, quantity: number): string {
    const locale = this.language.intlLocale();
    return items ? `${countItems(locale, items)} · ${countUnits(locale, quantity)}` : this.number(0);
  }

  protected worth(value: number): string {
    return value ? $localize`:@@stockCount.worth:قيمتها ${this.money(value)}:value: ج.م بالتكلفة` : '';
  }

  // ---- The sheet ---------------------------------------------------------------------------------

  protected readonly rowKey = (row: SheetRow) => row.productId;
  protected readonly rowTone = (row: SheetRow): RowTone => ((differenceOf(row) ?? 0) < 0 ? 'err' : '');
  protected readonly differenceOf = differenceOf;
  protected readonly valueOf = valueOf;
  protected readonly isInvalid = isInvalid;

  protected readonly columns = computed<readonly TableColumn<SheetRow>[]>(() => [
    { key: 'name', header: $localize`:@@products.name:المنتج` },
    { key: 'book', header: $localize`:@@stockCount.book:الدفتري`, width: '90px' },
    { key: 'counted', header: $localize`:@@stockCount.counted:الفعلي`, width: '120px' },
    { key: 'difference', header: $localize`:@@stockCount.difference:الفرق`, width: '90px' },
    ...(this.seesCost() ? [{ key: 'differenceValue', header: $localize`:@@stockCount.differenceValue:قيمة الفرق`, width: '110px' }] : []),
    { key: 'note', header: $localize`:@@stockCount.note:ملاحظة`, width: '30%' },
  ]);
  protected readonly noDifferences = $localize`:@@stockCount.noDifferences:مفيش فروقات`;
  protected readonly noProducts = $localize`:@@stockCount.noProducts:مفيش أصناف في الجرد ده`;

  /**
   * The products shown by «الفروقات بس», taken when it is turned on: a line whose quantity is being
   * corrected doesn't disappear under the fingers.
   */
  private readonly only = signal<ReadonlySet<number> | null>(null);
  protected readonly differencesOnly = computed(() => this.only() !== null);
  protected readonly shown = computed(() => {
    const only = this.only();
    return only ? this.rows().filter(({ productId }) => only.has(productId)) : this.rows();
  });

  protected showDifferences(on: boolean): void {
    this.only.set(on ? new Set(this.rows().filter((row) => differenceOf(row)).map(({ productId }) => productId)) : null);
  }

  /** «−٢», «+١». */
  protected signed(value: number, money = false): string {
    const size = money ? this.money(value) : this.number(Math.abs(value));
    if (!value) {
      return size;
    }
    return value < 0 ? `−${size}` : `+${size}`;
  }

  protected notePlaceholder(row: SheetRow): string {
    return (differenceOf(row) ?? 0) < 0 ? $localize`:@@stockCount.whyShort:ليه ناقص؟` : $localize`:@@stockCount.whyOver:ليه زيادة؟`;
  }

  /** The line whose box has the focus: not saved half typed. */
  private readonly editing = signal<number | null>(null);

  protected type(row: SheetRow, change: Partial<Pick<SheetRow, 'text' | 'note'>>): void {
    this.editing.set(row.productId);
    this.rows.update((rows) => rows.map((item) => (item.productId === row.productId ? { ...item, ...change } : item)));
  }

  protected left(): void {
    this.editing.set(null);
    if (this.pending().length) {
      this.timer ??= setTimeout(() => void this.save(), SAVE_DELAY);
    }
  }

  /** Enter goes to the next quantity, as on paper. */
  protected next(event: Event): void {
    event.preventDefault();
    const current = event.target as HTMLInputElement;
    const boxes = [...this.host.nativeElement.querySelectorAll<HTMLInputElement>('input[data-counted]')];
    const box = boxes[boxes.indexOf(current) + 1];
    if (box) {
      box.focus();
      box.select();
    } else {
      current.blur();
    }
  }

  // ---- Saving (D152) -----------------------------------------------------------------------------

  private timer: ReturnType<typeof setTimeout> | undefined;
  /** Saving and adding run one after the other, so an older answer never lands on a newer one. */
  private queue: Promise<unknown> = Promise.resolve();
  protected readonly saving = signal(false);
  protected readonly failure = signal<ApiError | null>(null);

  /** Changed, valid, and not being typed in. */
  private readonly pending = computed(() =>
    this.count()?.canCount ? this.rows().filter((row) => row.productId !== this.editing() && !isInvalid(row) && isDirty(row)) : [],
  );
  protected readonly unsaved = computed(() => !!this.count()?.canCount && this.rows().some(isDirty));

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  /** Saves what changed now; a failure stays on the screen with «حاول تاني». */
  protected save(): Promise<void> {
    clearTimeout(this.timer);
    this.timer = undefined;
    return this.enqueue(async () => {
      this.failure.set(null);
      this.saving.set(true);
      try {
        // Again for what was typed meanwhile.
        for (let lines = this.pending(); lines.length; lines = this.pending()) {
          this.accept(await firstValueFrom(this.service.save(this.countId(), lines.map(toSave))));
        }
      } catch (error: unknown) {
        this.refused(error);
      } finally {
        this.saving.set(false);
      }
    });
  }

  private enqueue(task: () => Promise<void>): Promise<void> {
    const run = this.queue.then(task);
    this.queue = run.catch(() => undefined);
    return run;
  }

  private accept(count: StockCount): void {
    this.rows.update((rows) => merge(rows, count.lines, this.editing(), this.language.intlLocale()));
    this.count.set(count);
  }

  private refused(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    if (STALE.includes(error.status)) {
      this.toast.error(error.message);
      this.reload();
    } else {
      this.failure.set(error);
    }
  }

  saveBeforeLeaving(): Promise<void> {
    this.editing.set(null);
    return this.save();
  }

  hasUnsavedChanges(): boolean {
    return this.unsaved();
  }

  protected reload(): void {
    this.failure.set(null);
    this.loaded.reload();
  }

  // ---- Adding a product --------------------------------------------------------------------------

  private readonly adder = viewChild(Combobox);

  protected readonly searchProducts: ComboboxSearch = (term) =>
    this.service.products(term).pipe(
      map((products) => {
        const there = new Set(this.rows().map(({ productId }) => productId));
        return products.map(({ id, code, name, isActive }): ComboboxOption => {
          const stopped = isActive ? null : $localize`:@@users.suspendedStatus:موقوف`;
          return { id, code, label: name, lockedReason: there.has(id) ? $localize`:@@stockCount.there:موجود في الجرد` : stopped };
        });
      }),
    );

  protected add(option: ComboboxOption | null): void {
    if (!option) {
      return;
    }
    const productId = Number(option.id);
    void this.enqueue(async () => {
      let added = false;
      try {
        this.accept(await firstValueFrom(this.service.add(this.countId(), productId)));
        this.only.update((only) => only && new Set([...only, productId]));
        added = true;
      } catch (error: unknown) {
        if (!(error instanceof ApiError)) {
          throw error;
        }
        this.toast.error(error.message);
      }
      afterNextRender(
        {
          write: () => {
            this.adder()?.value.set(null); // ready for the next product
            if (added) {
              this.host.nativeElement.querySelector<HTMLInputElement>(`input[data-counted="${productId}"]`)?.focus();
            }
          },
        },
        { injector: this.injector },
      );
    });
  }

  // ---- Approving and cancelling ------------------------------------------------------------------

  protected readonly busy = signal(false);

  /** «حوض المطبخ وشطّاف أكوا»: differences nobody explained; a warning only. */
  protected readonly unexplained = computed(() => {
    const names = this.rows().filter((row) => differenceOf(row) && !row.note.trim()).map(({ saved }) => saved.name);
    const locale = this.language.intlLocale();
    return names.length > NAMED_MAX ? countItems(locale, names.length) : joined(locale, names);
  });

  /** Why it can't be approved now (rule 5); '' when it can. */
  protected readonly blocked = computed(() => {
    if (!this.canApprove()) {
      return $localize`:@@stockCount.approveNeeds:محتاج صلاحية اعتماد الجرد`;
    }
    if (this.rows().some(isInvalid)) {
      return $localize`:@@stockCount.fixFirst:فيه كمية مكتوبة غلط. صلّحها الأول`;
    }
    const left = this.rows().length - this.totals().counted;
    return left ? $localize`:@@stockCount.left:لسه ${countItems(this.language.intlLocale(), left)}:items: من غير عدّ` : '';
  });

  protected async approve(): Promise<void> {
    if (this.busy() || this.blocked()) {
      return;
    }
    this.busy.set(true);
    try {
      await this.saveBeforeLeaving();
      if (this.unsaved() || !(await this.confirm.ask(this.approval()))) {
        return;
      }
      const { journalEntryNumber } = await firstValueFrom(this.service.approve(this.countId()));
      this.toast.success(
        journalEntryNumber
          ? $localize`:@@stockCount.approvedEntry:الجرد اتعتمد، والقيد ${journalEntryNumber}:number: اتسجل.`
          : $localize`:@@stockCount.approvedPlain:الجرد اتعتمد من غير قيد.`,
      );
      this.reload();
    } catch (error: unknown) {
      this.refused(error);
    } finally {
      this.busy.set(false);
    }
  }

  private approval(): ConfirmOptions {
    const { shortItems, shortQuantity, overItems, overQuantity, netValue } = this.totals();
    const consequences: string[] = [];
    if (shortItems) {
      consequences.push($localize`:@@stockCount.willDrop:${this.amount(shortItems, shortQuantity)}:amount: هتنقص من الرصيد.`);
    }
    if (overItems) {
      consequences.push($localize`:@@stockCount.willRise:${this.amount(overItems, overQuantity)}:amount: هتزيد على الرصيد.`);
    }
    if (!consequences.length) {
      consequences.push($localize`:@@stockCount.noChange:الرصيد كله مطابق، ومش هيتغير.`);
    } else if (!this.seesCost()) {
      consequences.push($localize`:@@stockCount.entryHidden:لو صافي الفرق ليه قيمة، هيتسجل قيد تسوية.`);
    } else if (netValue) {
      consequences.push($localize`:@@stockCount.entryOf:هيتسجل قيد تسوية بـ ${this.money(netValue)}:value: ج.م.`);
    } else {
      consequences.push($localize`:@@stockCount.noEntry:صافي الفرق صفر، فمفيش قيد هيتسجل.`);
    }
    consequences.push($localize`:@@stockCount.reopens:المخزن هيتفتح للحركة تاني.`);
    return {
      title: $localize`:@@stockCount.approveTitle:تعتمد ${this.heading()}:count:؟`,
      message: $localize`:@@stockCount.approveText:بعد الاعتماد الجرد مبيتعدلش ومبيتلغيش.`,
      consequences,
      confirmLabel: $localize`:@@stockCount.approve:اعتمد الجرد`,
    };
  }

  protected async cancel(): Promise<void> {
    if (this.busy()) {
      return;
    }
    const reason = await this.confirm.askReason({
      title: $localize`:@@stockCount.cancelTitle:تلغي ${this.heading()}:count:؟`,
      message: $localize`:@@stockCount.cancelText:الرصيد هيفضل زي ما هو، والمخزن هيتفتح للحركة. اللي اتعدّ مش هيتطبق.`,
      reasonMaxLength: countTextMaxLength,
      confirmLabel: $localize`:@@stockCount.cancel:الغي الجرد`,
      danger: true,
    });
    if (reason === null) {
      return;
    }
    this.busy.set(true);
    try {
      await this.saveBeforeLeaving();
      await firstValueFrom(this.service.cancel(this.countId(), reason));
      this.toast.success($localize`:@@stockCount.cancelDone:الجرد اتلغى، والمخزن اتفتح.`);
      this.reload();
    } catch (error: unknown) {
      this.refused(error);
    } finally {
      this.busy.set(false);
    }
  }

  // ---- Files -------------------------------------------------------------------------------------

  protected readonly printing = signal(false);

  protected async print(): Promise<void> {
    if (this.printing()) {
      return;
    }
    this.printing.set(true);
    try {
      await openPdf(this.document, this.service.sheet(this.countId()));
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error(error.message);
    } finally {
      this.printing.set(false);
    }
  }

  /** What the table shows: the whole sheet, or with «الفروقات بس» the differences report. */
  protected async export(): Promise<void> {
    await this.save();
    const differencesOnly = this.differencesOnly();
    const total = differencesOnly ? this.rows().filter((row) => differenceOf(row)).length : this.rows().length;
    const columns: readonly TableColumn<never>[] = [
      { key: 'code', header: $localize`:@@product.code:الكود` },
      ...this.columns().map(({ key, header }) => ({ key, header })),
    ];
    this.modal.open<boolean, ExportRequest>(ExportDialog, {
      data: {
        title: differencesOnly ? $localize`:@@stockCount.report:تقرير الفروقات` : this.heading(),
        path: `stock-counts/${this.countId()}/export`,
        fileNamePrefix: differencesOnly ? 'stock-count-differences' : 'stock-count',
        columns,
        filters: { differencesOnly: String(differencesOnly) },
        page: 1,
        pageSize: total,
        pageCount: total,
        total,
        selection: [],
        whole: true,
      },
    });
  }

  // ---- Small things ------------------------------------------------------------------------------

  protected when(value: string | null): string {
    return formatWhen(this.language.intlLocale(), value);
  }

  private number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 3);
  }

  /** Without its sign. */
  protected money(value: number): string {
    return formatMoney(this.language.intlLocale(), Math.abs(value));
  }
}
