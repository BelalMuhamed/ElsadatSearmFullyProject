import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  WritableSignal,
  afterNextRender,
  computed,
  effect,
  inject,
  linkedSignal,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom, map, switchMap, tap } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { openPdf } from '../../shared/export/open-pdf';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { formatNumber } from '../../shared/pipes/format.pipes';
import { countItems, countUnits, counted } from '../../shared/text/counts';
import { quantityOf } from '../../shared/text/numbers';
import { Button, Combobox, ComboboxOption, ComboboxSearch, Field, InputControl, Note, Skeleton, State, ToastService } from '../../shared/ui';
import { WarehouseLookup } from '../warehouses/warehouses.models';
import { WarehousesService } from '../warehouses/warehouses.service';
import { CreatedTransfer, TransferProduct, noteMaxLength } from './transfers.models';
import { TransfersService } from './transfers.service';

/** A product being moved. */
interface DraftLine {
  readonly productId: number;
  readonly code: string;
  readonly name: string;
  readonly isActive: boolean;
  /** What the source holds; null while it is read. */
  readonly available: number | null;
  /** Reading it failed. */
  readonly failed: boolean;
  /** The quantity as typed. */
  readonly text: string;
}

/**
 * Screen 33 — moving goods between two warehouses, made for a tablet (M4-S7). Out of my own
 * warehouse (or with `Inventory.Transfers.Approve`) it happens at once and prints the slip; out of
 * someone else's it is sent to its keeper as a request (D146). `?from=` and `?product=` start it
 * from a product's file. Changing the source keeps the lines and reads what it holds again (D144).
 */
@Component({
  selector: 'sr-transfer-page',
  imports: [Button, Combobox, Field, InputControl, Note, RouterLink, Skeleton, State],
  templateUrl: './transfer-page.html',
  styleUrl: './transfer-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TransferPage implements HasUnsavedChanges {
  private readonly transfers = inject(TransfersService);
  private readonly warehousesService = inject(WarehousesService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);
  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;

  private readonly canView = computed(() => this.auth.can(InventoryPermissions.transfersView));
  /** Where «إلغاء» goes. */
  protected readonly back = computed(() => (this.canView() ? '/stores/transfers' : '/'));
  protected readonly noteMaxLength = noteMaxLength;

  // ---- The two warehouses ----------------------------------------------------------------------

  private readonly loaded = rxResource({ stream: () => this.warehousesService.lookup() });
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  /** The inactive ones aren't offered; one being counted shows locked. */
  protected readonly warehouses = computed<readonly WarehouseLookup[] | null>(() =>
    this.loaded.hasValue() ? this.loaded.value().filter(({ status }) => status !== 'Inactive') : null,
  );
  private readonly open = computed(() => this.warehouses()?.filter(({ status }) => status === 'Active') ?? []);
  private readonly mine = computed(() => this.open().find(({ isMine }) => isMine)?.id ?? null);

  /** The URL's, else the default one unless the goods come to it. */
  protected readonly from = this.choice(() => {
    const asked = this.open().find(({ id }) => String(id) === this.query.get('from'));
    return asked?.id ?? this.open().find(({ id, isDefault }) => isDefault && id !== this.mine())?.id ?? null;
  });
  /** My warehouse, unless the goods leave it. */
  protected readonly to = this.choice(() => {
    const mine = this.mine();
    return mine !== null && String(mine) !== this.query.get('from') ? mine : null;
  });

  /** A picked warehouse: starts at `first`, then stays through a reload while it can still be used. */
  private choice(first: () => number | null): WritableSignal<number | null> {
    return linkedSignal<readonly WarehouseLookup[] | null, number | null>({
      source: this.warehouses,
      computation: (list, previous) => {
        if (!previous?.source) {
          return first();
        }
        return list?.some(({ id, status }) => id === previous.value && status === 'Active') ? previous.value : null;
      },
    });
  }

  protected readonly source = computed(() => this.warehouses()?.find(({ id }) => id === this.from()) ?? null);
  protected readonly target = computed(() => this.warehouses()?.find(({ id }) => id === this.to()) ?? null);
  /** Out of someone else's warehouse: its keeper has to agree (D146). */
  protected readonly asks = computed(() => !!this.source() && !this.source()?.isMine && !this.auth.can(InventoryPermissions.transfersApprove));

  protected pickFrom(event: Event): void {
    this.from.set(picked(event));
    this.readAll();
  }

  protected pickTo(event: Event): void {
    this.to.set(picked(event));
  }

  protected swap(): void {
    const from = this.from();
    this.from.set(this.to());
    this.to.set(from);
    this.readAll();
  }

  protected reload(): void {
    this.loaded.reload();
  }

  // ---- Adding a product ------------------------------------------------------------------------

  private readonly adder = viewChild(Combobox);
  /** The products the last searches answered, by id. */
  private readonly found = new Map<number, TransferProduct>();
  protected readonly addLabel = computed(() => {
    const name = this.source()?.name;
    return name
      ? $localize`:@@transfer.add:ضيف منتج — بيظهر بس اللي ليه رصيد في ${name}:warehouse:`
      : $localize`:@@transfer.pickFromFirst:اختار المخزن اللي هتحوّل منه الأول`;
  });

  protected readonly searchProducts: ComboboxSearch = (term) =>
    this.transfers.products(this.from() ?? 0, term).pipe(
      map((products) =>
        products.map((product): ComboboxOption => {
          this.found.set(product.id, product);
          return {
            id: product.id,
            code: product.code,
            label: `${product.name} · ${this.number(product.available)}`,
            lockedReason: product.isActive ? null : $localize`:@@users.suspendedStatus:موقوف`,
          };
        }),
      ),
    );

  protected add(option: ComboboxOption | null): void {
    const product = option && this.found.get(Number(option.id));
    if (!product) {
      return;
    }
    this.addLine(product);
    afterNextRender(
      {
        write: () => {
          this.adder()?.value.set(null); // ready for the next product
          this.focusQuantity(product.id);
        },
      },
      { injector: this.injector },
    );
  }

  /** A product already there keeps its line. */
  private addLine(product: TransferProduct): void {
    if (this.lines().some(({ productId }) => productId === product.id)) {
      return;
    }
    const { id: productId, code, name, isActive, available } = product;
    this.lines.update((lines) => [...lines, { productId, code, name, isActive, available: available ?? 0, failed: false, text: this.number(1) }]);
  }

  // ---- The lines -------------------------------------------------------------------------------

  protected readonly lines = signal<readonly DraftLine[]>([]);
  /** Grows with every change of the source, so an answer about the old one is dropped. */
  private turn = 0;

  constructor() {
    // The product the page was opened for, once its warehouse is known.
    const asked = Number(this.query.get('product'));
    if (Number.isInteger(asked) && asked > 0) {
      const once = effect(() => {
        const from = this.from();
        if (from !== null) {
          once.destroy();
          untracked(() => this.addAsked(from, asked));
        }
      });
    }
  }

  private addAsked(from: number, productId: number): void {
    const turn = this.turn;
    this.transfers
      .products(from, '', productId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (products) => {
          const product = products.find(({ id }) => id === productId);
          if (product && turn === this.turn) {
            this.addLine(product);
          }
        },
        // The user adds it by hand; the search says what is wrong.
        error: (error: unknown) => this.say(error),
      });
  }

  /** Reads what the source holds of every line again (D144). */
  protected readAll(): void {
    this.turn++;
    this.failure.set(null);
    const from = this.from();
    this.lines.update((lines) => lines.map((line) => ({ ...line, available: null, failed: false })));
    if (from !== null) {
      this.lines().forEach((line) => this.read(line, from, this.turn));
    }
  }

  private read({ productId, code }: DraftLine, from: number, turn: number): void {
    this.transfers
      .products(from, code, productId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (products) => {
          const product = products.find(({ id }) => id === productId);
          this.patch(turn, productId, { available: product?.available ?? 0, isActive: product?.isActive ?? true });
        },
        error: (error: unknown) => {
          if (!(error instanceof ApiError)) {
            throw error;
          }
          this.patch(turn, productId, { failed: true });
        },
      });
  }

  private patch(turn: number, productId: number, change: Partial<DraftLine>): void {
    if (turn === this.turn) {
      this.lines.update((lines) => lines.map((line) => (line.productId === productId ? { ...line, ...change } : line)));
    }
  }

  protected type(line: DraftLine, event: Event): void {
    this.patch(this.turn, line.productId, { text: (event.target as HTMLInputElement).value });
  }

  protected step(line: DraftLine, by: 1 | -1): void {
    this.patch(this.turn, line.productId, { text: this.number(Math.max((quantityOf(line.text) ?? 0) + by, 1)) });
  }

  protected canLess(line: DraftLine): boolean {
    return (quantityOf(line.text) ?? 0) > 1;
  }

  protected canMore(line: DraftLine): boolean {
    return (quantityOf(line.text) ?? 0) + 1 <= (line.available ?? 0);
  }

  protected remove(line: DraftLine): void {
    this.lines.update((lines) => lines.filter(({ productId }) => productId !== line.productId));
    // Not the product box: it would open its list over the lines.
    this.host.nativeElement.querySelector<HTMLElement>('.lines')?.focus();
  }

  /** «متاح في السادات ٣٢». */
  protected held(line: DraftLine): string {
    return line.available === null
      ? $localize`:@@transfer.reading:بنشوف المتاح…`
      : $localize`:@@transfer.available:متاح في ${this.source()?.name ?? ''}:warehouse: ${this.number(line.available)}:quantity:`;
  }

  /** What has to be fixed in a line; '' = nothing. */
  protected problem(line: DraftLine): string {
    const { available } = line;
    if (line.failed) {
      return $localize`:@@transfer.readFailed:مقدرناش نعرف المتاح`;
    }
    if (available === null) {
      return '';
    }
    if (!line.isActive) {
      return $localize`:@@transfer.stopped:المنتج موقوف — شيل السطر`;
    }
    if (available <= 0) {
      return $localize`:@@transfer.nothing:مفيش منه في ${this.source()?.name ?? ''}:warehouse: — شيل السطر`;
    }
    const quantity = quantityOf(line.text);
    if (quantity === null) {
      return $localize`:@@transfer.quantityNeeded:اكتب كمية أكبر من صفر، ولحد ٣ أرقام عشرية`;
    }
    return quantity > available ? $localize`:@@transfer.tooMuch:متاح ${this.number(available)}:quantity: بس — قلّل الكمية` : '';
  }

  // ---- Confirming ------------------------------------------------------------------------------

  /** The note on the slip, or why the goods are asked for. */
  protected readonly note = signal('');
  protected readonly busy = signal(false);
  protected readonly failure = signal<ApiError | null>(null);
  private readonly saved = signal(false);

  protected readonly summary = computed(() => {
    const locale = this.language.intlLocale();
    const total = this.lines().reduce((sum, line) => sum + (quantityOf(line.text) ?? 0), 0);
    return `${countItems(locale, this.lines().length)} · ${countUnits(locale, total)}`;
  });

  protected readonly action = computed(() => {
    if (this.asks()) {
      return $localize`:@@transfer.ask:ابعت الطلب لأمين المخزن`;
    }
    return this.canView() ? $localize`:@@transfer.confirmPrint:أكّد التحويل واطبع الإذن` : $localize`:@@transfer.confirm:أكّد التحويل`;
  });

  protected readonly blocked = computed(() => {
    if (this.from() === null) {
      return $localize`:@@transfer.noFrom:اختار المخزن اللي هتحوّل منه`;
    }
    if (this.to() === null) {
      return $localize`:@@transfer.noTo:اختار المخزن اللي هتحوّل له`;
    }
    const lines = this.lines();
    if (!lines.length) {
      return $localize`:@@transfer.noLines:ضيف منتج واحد على الأقل`;
    }
    const wrong = lines.filter((line) => this.problem(line)).length;
    if (wrong) {
      return counted(this.language.intlLocale(), wrong, {
        zero: '',
        one: $localize`:@@transfer.fixOne:سطر واحد محتاج تصليح قبل التأكيد`,
        two: $localize`:@@transfer.fixTwo:سطرين محتاجين تصليح قبل التأكيد`,
        few: (n) => $localize`:@@transfer.fixFew:${n}:count: سطور محتاجة تصليح قبل التأكيد`,
        other: (n) => $localize`:@@transfer.fixOther:${n}:count: سطر محتاج تصليح قبل التأكيد`,
      });
    }
    if (lines.some(({ available }) => available === null)) {
      return $localize`:@@transfer.reading:بنشوف المتاح…`;
    }
    return this.asks() && !this.note().trim() ? $localize`:@@transfer.reasonNeeded:اكتب سبب الطلب` : '';
  });

  protected async confirm(): Promise<void> {
    const fromWarehouseId = this.from();
    const toWarehouseId = this.to();
    if (this.busy() || this.blocked() || fromWarehouseId === null || toWarehouseId === null) {
      return;
    }
    const lines = this.lines().map(({ productId, text }) => ({ productId, quantity: quantityOf(text) ?? 0 }));
    const body = { fromWarehouseId, toWarehouseId, lines };
    const note = this.note().trim();
    this.busy.set(true);
    this.failure.set(null);
    try {
      if (this.asks()) {
        await firstValueFrom(this.transfers.ask({ ...body, reason: note }));
        this.toast.success($localize`:@@transfer.asked:الطلب اتبعت. هيوصلك إشعار لما يتردّ عليه.`);
        await this.leave(['/stores/transfers'], { tab: 'requests' });
      } else {
        await this.move({ ...body, note: note || null });
      }
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.readAll(); // the stock may have moved meanwhile: each line shows what is left
      this.failure.set(error);
      this.reload(); // and so may the warehouse's keeper or state
    } finally {
      this.busy.set(false);
    }
  }

  /** Makes the transfer and opens its slip; a slip that didn't open doesn't undo the transfer. */
  private async move(body: Parameters<TransfersService['create']>[0]): Promise<void> {
    let made: CreatedTransfer | undefined;
    const create = this.transfers.create(body).pipe(tap((transfer) => (made = transfer)));
    try {
      if (this.canView()) {
        await openPdf(this.document, create.pipe(switchMap(({ id }) => this.transfers.slip(id))));
      } else {
        await firstValueFrom(create);
      }
    } catch (error: unknown) {
      if (!made || !(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error($localize`:@@transfer.slipFailed:التحويل اتعمل، بس الإذن متفتحش. اطبعه من هنا.`);
    }
    if (made) {
      this.toast.success($localize`:@@transfer.done:اتعمل التحويل ${made.number}:number:.`);
      await this.leave(['/stores/transfers', made.id]);
    }
  }

  /** To what was just made; without the transfers' View, an empty page for the next one. */
  private async leave(commands: readonly (string | number)[], queryParams = {}): Promise<void> {
    if (this.canView()) {
      this.saved.set(true);
      await this.router.navigate([...commands], { queryParams });
    } else {
      this.lines.set([]);
      this.note.set('');
    }
  }

  hasUnsavedChanges(): boolean {
    return !this.saved() && this.lines().length > 0;
  }

  // ---- Small things ----------------------------------------------------------------------------

  private focusQuantity(productId: number): void {
    const box = this.host.nativeElement.querySelector<HTMLInputElement>(`[data-quantity="${productId}"]`);
    box?.focus();
    box?.select();
  }

  private say(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
  }

  private number(value: number | null): string {
    return formatNumber(this.language.intlLocale(), value, 3);
  }
}

function picked(event: Event): number | null {
  return Number((event.target as HTMLSelectElement).value) || null;
}
