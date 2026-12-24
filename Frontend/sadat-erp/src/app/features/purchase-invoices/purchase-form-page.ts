import {
  ChangeDetectionStrategy,
  Component,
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
import { FormField, TreeValidationResult, ValidationError, applyEach, form, maxLength, required, submit, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom, map, of, switchMap, timer } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { PurchasesPermissions } from '../../core/permissions/permission-codes';
import { errorOf } from '../../shared/forms/forms';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { SrMoneyPipe, formatMoney } from '../../shared/pipes/format.pipes';
import { countLines, countUnits, counted, joined } from '../../shared/text/counts';
import { cleanNumber, quantityOf } from '../../shared/text/numbers';
import {
  Button,
  Card,
  Chip,
  Combobox,
  ComboboxOption,
  ComboboxSearch,
  ConfirmService,
  Crumb,
  DateInput,
  Field,
  InputControl,
  ModalService,
  Note,
  PageHeader,
  Seg,
  SegOption,
  Skeleton,
  State,
  ToastService,
  formatDay,
  today,
} from '../../shared/ui';
import { conflictCode } from '../company/company.models';
import { SupplierBalance } from '../suppliers/supplier-balance';
import { LinesImportData, LinesImportDialog } from './lines-import-dialog';
import { PurchaseDraftActions } from './purchase-draft-actions';
import {
  PurchaseForm,
  PurchaseLineForm,
  emptyPurchase,
  importedLine,
  newLine,
  purchaseLineError,
  samePurchase,
  toPurchaseForm,
  toPurchaseRequest,
} from './purchase-form';
import {
  DiscountType,
  ImportedPurchaseLine,
  LastPurchasePrice,
  MAX_PURCHASE_LINES,
  PURCHASE_NOTE_MAX,
  PurchaseErrors,
  PurchaseInvoiceDetails,
  PurchaseProduct,
  SUPPLIER_NUMBER_MAX,
} from './purchase-invoices.models';
import { PurchaseInvoicesService } from './purchase-invoices.service';
import { isMoney, isPercent, isQuantity, isUnitPrice, liveTotals } from './purchase-totals';

/** Wait after the last key before asking about the supplier's number, in milliseconds. */
const NUMBER_DELAY = 400;

const LIST = '/purchases/invoices';

/**
 * Screen 23 — a purchase invoice's draft (M6-S5, contract M6 §2.2). `/purchases/invoices/new` writes
 * a new one, `/purchases/invoices/{id}/edit` changes a saved one. A draft moves no stock and posts no
 * entry; «احفظ وأكّد» saves it and opens screen 24, for who may confirm.
 *
 * The amounts are computed while typing with the server's own rules. Three things warn and never
 * block: a price above the last purchase, the supplier's number used before (D168), and a product on
 * more than one line (D170).
 */
@Component({
  selector: 'sr-purchase-form-page',
  imports: [
    Button,
    Card,
    Chip,
    Combobox,
    DateInput,
    Field,
    FormField,
    InputControl,
    Note,
    PageHeader,
    RouterLink,
    Seg,
    Skeleton,
    SrMoneyPipe,
    State,
    SupplierBalance,
  ],
  templateUrl: './purchase-form-page.html',
  styleUrl: './purchase-form-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PurchaseFormPage implements HasUnsavedChanges {
  private readonly invoices = inject(PurchaseInvoicesService);
  private readonly drafts = inject(PurchaseDraftActions);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly confirm = inject(ConfirmService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly injector = inject(Injector);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** The route's `:id`; absent on `/purchases/invoices/new`. */
  readonly id = input<string>();

  protected readonly today = today();
  protected readonly errorOf = errorOf;
  protected readonly isNew = computed(() => this.id() === undefined);
  private readonly invoiceId = computed(() => {
    const id = Number(this.id());
    return Number.isInteger(id) && id > 0 ? id : null;
  });
  protected readonly canConfirm = computed(() => this.auth.can(PurchasesPermissions.invoicesConfirm));
  protected readonly canDelete = computed(() => !this.isNew() && this.auth.can(PurchasesPermissions.invoicesDelete));

  // ---- What is on the server -----------------------------------------------------------------

  private readonly loaded = rxResource({
    params: () => ({ id: this.invoiceId(), isNew: this.isNew() }),
    stream: ({ params }) => (params.id ? this.invoices.get(params.id) : of(null)),
  });
  protected readonly invoice = computed<PurchaseInvoiceDetails | null>(() => (this.loaded.hasValue() ? this.loaded.value() : null));

  /** Only a new invoice asks for the rate; a draft has its own. */
  private readonly defaultVat = rxResource({
    params: () => (this.isNew() ? true : undefined),
    stream: () => this.invoices.vatRate(),
  });

  protected readonly loadError = computed(() => {
    if (!this.isNew() && this.invoiceId() === null) {
      return new ApiError(404, PurchaseErrors.notFound, $localize`:@@purchase.notFound:الفاتورة دي مش موجودة.`);
    }
    return resourceError(this.isNew() ? this.defaultVat.error() : this.loaded.error());
  });
  /** Confirmed or cancelled: read on its details page. */
  protected readonly locked = computed(() => {
    const invoice = this.invoice();
    return invoice !== null && invoice.status !== 'Draft';
  });

  protected readonly title = computed(() =>
    this.isNew() ? $localize`:@@nav.purchases.new:فاتورة شراء جديدة` : $localize`:@@route.purchaseEdit:تعديل مسودة شراء`,
  );
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.purchases:المشتريات` },
    { label: $localize`:@@nav.purchases.invoices:فواتير الشراء`, link: LIST },
    { label: this.title() },
  ]);

  // ---- The form ------------------------------------------------------------------------------

  /** What the form started from; null until it is read. */
  private readonly baseline = linkedSignal<PurchaseForm | null>(() => {
    if (this.isNew()) {
      return this.defaultVat.hasValue() ? emptyPurchase(this.defaultVat.value()) : null;
    }
    const invoice = this.invoice();
    return invoice?.status === 'Draft' ? toPurchaseForm(invoice) : null;
  });
  protected readonly ready = computed(() => this.baseline() !== null);
  protected readonly model = linkedSignal<PurchaseForm>(() => this.baseline() ?? emptyPurchase(null));
  protected readonly dirty = computed(() => this.ready() && !samePurchase(this.model(), this.baseline()));

  protected readonly error = signal<ApiError | null>(null);
  protected readonly busy = signal<'save' | 'confirm' | 'delete' | null>(null);

  protected readonly totals = computed(() => liveTotals(this.model()));

  protected readonly form = form(this.model, (path) => {
    required(path.supplier, { message: $localize`:@@purchase.supplierRequired:اختار المورد.` });
    maxLength(path.supplierInvoiceNumber, SUPPLIER_NUMBER_MAX, { message: tooLong(SUPPLIER_NUMBER_MAX) });
    validate(path.supplierInvoiceDate, ({ value }) =>
      value() && value()! > today() ? { kind: 'future', message: $localize`:@@journal.futureDate:التاريخ مينفعش يبقى بعد النهارده.` } : null,
    );
    maxLength(path.note, PURCHASE_NOTE_MAX, { message: tooLong(PURCHASE_NOTE_MAX) });
    validate(path.lines, ({ value }) =>
      value().length ? null : { kind: 'required', message: $localize`:@@purchase.noLines:ضيف منتج واحد على الأقل.` },
    );
    applyEach(path.lines, (line) => {
      validate(line.quantity, ({ value }) => (isQuantity(value()) ? null : { kind: 'quantity', message: quantityInvalid }));
      validate(line.unitPrice, ({ value }) => (isUnitPrice(value()) ? null : { kind: 'price', message: priceInvalid }));
      validate(line.discount, ({ value, valueOf }) => {
        const [live] = liveTotals({
          lines: [{ quantity: valueOf(line.quantity), unitPrice: valueOf(line.unitPrice), discountType: valueOf(line.discountType), discount: value() }],
          discountType: 'Percent',
          discount: '',
          vatRate: '',
        }).lines;
        return discountError(valueOf(line.discountType), value(), live.discountTooBig);
      });
    });
    validate(path.discount, ({ value, valueOf }) => discountError(valueOf(path.discountType), value(), this.totals().discountTooBig));
    validate(path.vatRate, ({ value }) =>
      isPercent(value()) ? null : { kind: 'percent', message: $localize`:@@purchase.percentInvalid:نسبة من صفر لـ ١٠٠.` },
    );
  });

  protected readonly discountTypes: readonly SegOption<DiscountType>[] = [
    { value: 'Percent', label: $localize`:@@purchase.percent:٪` },
    { value: 'Amount', label: $localize`:@@customerFile.currency:ج.م` },
  ];

  protected setDiscountType(type: DiscountType | null): void {
    if (type) {
      this.model.update((value) => ({ ...value, discountType: type }));
    }
  }

  // ---- The supplier ----------------------------------------------------------------------------

  protected readonly searchSuppliers: ComboboxSearch = (term) =>
    this.invoices.suppliers('Purchase', term).pipe(map((suppliers) => suppliers.map(({ id, name, phone }) => ({ id, code: phone, label: name }))));

  private readonly supplierId = computed(() => {
    const supplier = this.model().supplier;
    return supplier ? Number(supplier.id) : null;
  });
  /** What we owe the picked supplier; the server sends null to who may not see balances. */
  private readonly supplierBalance = rxResource({
    params: () => this.supplierId() ?? undefined,
    stream: ({ params: id }) =>
      this.invoices.suppliers('Any', '', id).pipe(map((suppliers) => suppliers.find((supplier) => supplier.id === id)?.balance ?? null)),
  });
  protected readonly balance = computed(() => (this.supplierBalance.hasValue() ? this.supplierBalance.value() : null));

  /** The invoice this supplier's number is already on (D168); asked again as either changes. */
  private readonly numberUse = rxResource({
    params: () => {
      const supplierId = this.supplierId();
      const number = this.model().supplierInvoiceNumber.trim();
      return supplierId && number && number.length <= SUPPLIER_NUMBER_MAX ? { supplierId, number } : undefined;
    },
    stream: ({ params: { supplierId, number } }) =>
      timer(NUMBER_DELAY).pipe(switchMap(() => this.invoices.supplierNumberUse(supplierId, number, this.invoiceId()))),
    equal: (a, b) => a?.id === b?.id,
  });
  protected readonly repeatedNumber = computed(() => {
    const use = this.numberUse.hasValue() ? this.numberUse.value() : null;
    if (!use) {
      return '';
    }
    const date = formatDay(this.language.intlLocale(), use.date);
    return use.number
      ? $localize`:@@purchase.numberUsed:الرقم ده متسجل لنفس المورد على الفاتورة ${use.number}:number: بتاريخ ${date}:date:. اتأكد إنها مش نفس الورقة.`
      : $localize`:@@purchase.numberUsedDraft:الرقم ده متسجل لنفس المورد على مسودة بتاريخ ${date}:date:. اتأكد إنها مش نفس الورقة.`;
  });

  // ---- The last prices -------------------------------------------------------------------------

  private readonly productIds = computed(() => [...new Set(this.model().lines.map(({ productId }) => productId))].sort((a, b) => a - b).join(','));
  private readonly pricesRead = rxResource({
    params: () => this.productIds() || undefined,
    stream: ({ params: ids }) => this.invoices.lastPrices(ids.split(',').map(Number)),
  });
  /** Keeps the known prices while a new product's is read, so the column doesn't blink. */
  private readonly prices = linkedSignal<readonly LastPurchasePrice[] | null, ReadonlyMap<number, LastPurchasePrice>>({
    source: () => (this.pricesRead.hasValue() ? this.pricesRead.value() : null),
    computation: (read, previous) => (read ? new Map(read.map((price) => [price.productId, price])) : (previous?.value ?? new Map())),
  });
  protected readonly pricesFailed = computed(() => this.pricesRead.status() === 'error');

  protected lastPrice(line: PurchaseLineForm): LastPurchasePrice | undefined {
    return this.prices().get(line.productId);
  }

  protected isDearer(line: PurchaseLineForm): boolean {
    const last = this.lastPrice(line);
    return !!last && isUnitPrice(line.unitPrice) && Number(cleanNumber(line.unitPrice)) > last.unitPrice;
  }

  protected readonly dearerNote = computed(() => {
    const count = this.model().lines.filter((line) => this.isDearer(line)).length;
    return count
      ? counted(this.language.intlLocale(), count, {
          zero: '',
          one: $localize`:@@purchase.dearer.one:سعر واحد أعلى من آخر مرة اشترينا بيها (▲). مش غلط، بس اتأكد إنه زي الورقة.`,
          two: $localize`:@@purchase.dearer.two:سعرين أعلى من آخر مرة اشترينا بيها (▲). مش غلط، بس اتأكد إنهم زي الورقة.`,
          few: (n) => $localize`:@@purchase.dearer.few:${n}:count: أسعار أعلى من آخر مرة اشترينا بيها (▲). مش غلط، بس اتأكد إنهم زي الورقة.`,
          other: (n) => $localize`:@@purchase.dearer.other:${n}:count: سعر أعلى من آخر مرة اشترينا بيها (▲). مش غلط، بس اتأكد إنهم زي الورقة.`,
        })
      : '';
  });

  // ---- The lines -------------------------------------------------------------------------------

  private readonly adder = viewChild<Combobox>('adder');
  /** The products the picker listed, by id. */
  private readonly found = new Map<number, PurchaseProduct>();

  protected readonly linesHeading = computed(() => {
    const locale = this.language.intlLocale();
    const lines = this.model().lines;
    const title = $localize`:@@purchase.products:المنتجات`;
    // Summed in thousandths: 0.1 + 0.2 pieces is 0.3.
    const units = lines.reduce((sum, line) => sum + Math.round((quantityOf(line.quantity) ?? 0) * 1000), 0) / 1000;
    return lines.length ? `${title} · ${countLines(locale, lines.length)} · ${countUnits(locale, units)}` : title;
  });

  /** Products on more than one line (D170): allowed, but worth a look. */
  private readonly repeated = computed(() => {
    const seen = new Set<number>();
    const repeated = new Map<number, string>();
    for (const line of this.model().lines) {
      if (seen.has(line.productId)) {
        repeated.set(line.productId, line.name);
      }
      seen.add(line.productId);
    }
    return repeated;
  });
  protected readonly repeatedNote = computed(() => {
    const names = [...this.repeated().values()];
    return names.length
      ? $localize`:@@purchase.repeated:مكرر في أكتر من سطر: ${joined(this.language.intlLocale(), names)}:products:. لو مقصود كمّل عادي.`
      : '';
  });

  protected readonly full = computed(() => this.model().lines.length >= MAX_PURCHASE_LINES);
  protected readonly fullReason = computed(() => (this.full() ? $localize`:@@purchase.maxLines:الفاتورة بتاخد ${MAX_PURCHASE_LINES}:max: سطر بالكتير.` : ''));

  protected readonly searchProducts: ComboboxSearch = (term) =>
    this.invoices.products(term).pipe(
      map((products) =>
        products.map((product): ComboboxOption => {
          this.found.set(product.id, product);
          return { id: product.id, code: product.code, label: product.name };
        }),
      ),
    );

  protected addProduct(option: ComboboxOption | null): void {
    const product = option && this.found.get(Number(option.id));
    if (!product || this.full()) {
      return;
    }
    const line = newLine(product);
    this.addLines([line]);
    afterNextRender(
      {
        write: () => {
          this.adder()?.value.set(null); // ready for the next product
          const box = this.host.nativeElement.querySelector<HTMLInputElement>(`[data-quantity="${line.key}"]`);
          box?.focus();
          box?.select();
        },
      },
      { injector: this.injector },
    );
  }

  protected async importLines(): Promise<void> {
    const ref = this.modal.open<readonly ImportedPurchaseLine[], LinesImportData>(LinesImportDialog, {
      data: { room: MAX_PURCHASE_LINES - this.model().lines.length },
      wide: true,
    });
    const lines = await firstValueFrom(ref.closed);
    if (lines?.length) {
      this.addLines(lines.map(importedLine));
      const added = countLines(this.language.intlLocale(), lines.length);
      this.toast.success($localize`:@@purchase.linesAdded:اتضاف ${added}:lines: من الملف. راجعهم واحفظ المسودة.`);
    }
  }

  private addLines(lines: readonly PurchaseLineForm[]): void {
    this.model.update((value) => ({ ...value, lines: [...value.lines, ...lines] }));
  }

  protected removeLine(index: number): void {
    this.model.update((value) => ({ ...value, lines: value.lines.filter((_, i) => i !== index) }));
  }

  // ---- Actions -------------------------------------------------------------------------------

  hasUnsavedChanges(): boolean {
    return this.dirty() && this.busy() === null;
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.dirty() && this.auth.user()) {
      event.preventDefault();
    }
  }

  protected reload(): void {
    if (this.isNew()) {
      this.defaultVat.reload();
    } else {
      this.loaded.reload();
    }
  }

  /** `confirm` = «احفظ وأكّد»: saves, then opens the page that picks the warehouses (screen 24). */
  protected async save(then: 'save' | 'confirm' = 'save'): Promise<void> {
    if (this.busy()) {
      return;
    }
    const saved = this.invoice();
    if (then === 'confirm' && saved && !this.dirty()) {
      void this.router.navigate([LIST, saved.id, 'confirm']);
      return;
    }
    this.busy.set(then);
    try {
      await submit(this.form, {
        action: () => this.send(then),
        // The wrong box may be far down a long invoice.
        onInvalid: () => this.form().errorSummary()[0]?.fieldTree().focusBoundControl(),
      });
    } finally {
      this.busy.set(null);
    }
  }

  private async send(then: 'save' | 'confirm'): Promise<TreeValidationResult> {
    const body = toPurchaseRequest(this.model());
    const invoice = this.invoice();
    let id = invoice?.id;
    this.error.set(null);
    try {
      if (invoice) {
        await firstValueFrom(this.invoices.update(invoice.id, body, invoice.rowVersion));
      } else {
        id = (await firstValueFrom(this.invoices.add(body))).id;
      }
    } catch (failure: unknown) {
      if (!(failure instanceof ApiError)) {
        throw failure;
      }
      return this.failed(failure);
    }
    this.toast.success($localize`:@@purchase.saved:المسودة اتحفظت. المخزون والحسابات متغيّروش لحد ما تتأكد.`);
    this.leave(then === 'confirm' && id ? [LIST, id, 'confirm'] : [LIST]);
    return undefined;
  }

  /** A field error under its field (lines too); 409 on the draft itself asks to reload; the rest on top. */
  private async failed(failure: ApiError): Promise<ValidationError.WithFieldTree[]> {
    if (failure.code === conflictCode || failure.code === PurchaseErrors.notDraft) {
      await this.conflict();
      return [];
    }
    const errors: ValidationError.WithFieldTree[] = [];
    const top: string[] = [];
    for (const [key, messages] of Object.entries(failure.fieldErrors)) {
      const message = messages.join(' ');
      const line = purchaseLineError(key);
      const row = line ? this.form.lines[line.line] : undefined;
      if (line && row) {
        errors.push({ kind: 'server', message, fieldTree: row[line.field] });
      } else if (key === 'supplierId') {
        errors.push({ kind: 'server', message, fieldTree: this.form.supplier });
      } else if (key === 'discountValue' || key === 'discountType') {
        errors.push({ kind: 'server', message, fieldTree: this.form.discount });
      } else if (key === 'supplierInvoiceNumber' || key === 'supplierInvoiceDate' || key === 'vatRate' || key === 'note' || key === 'lines') {
        errors.push({ kind: 'server', message, fieldTree: this.form[key] });
      } else {
        top.push(message);
      }
    }
    if (errors.length === 0 || top.length) {
      this.error.set(top.length ? new ApiError(failure.status, failure.code, top.join(' '), failure.traceId) : failure);
    }
    return errors;
  }

  private async conflict(): Promise<void> {
    const sure = await this.confirm.ask({
      title: $localize`:@@purchase.conflictTitle:حد تاني غيّر المسودة دي`,
      message: $localize`:@@purchase.conflictText:اتعدّلت أو اتأكدت بعد ما فتحتها. حمّل النسخة الجديدة؛ تعديلاتك اللي متحفظتش هتروح.`,
      confirmLabel: $localize`:@@userPermissions.conflictReload:حمّل النسخة الجديدة`,
    });
    if (sure) {
      this.loaded.reload();
    }
  }

  protected async remove(): Promise<void> {
    const invoice = this.invoice();
    if (!invoice || this.busy()) {
      return;
    }
    this.busy.set('delete');
    try {
      if (await this.drafts.remove(invoice.id, invoice.supplier.name)) {
        this.leave();
      }
    } finally {
      this.busy.set(null);
    }
  }

  /** Nothing is left to lose, so the guard doesn't ask. */
  private leave(to: readonly (string | number)[] = [LIST]): void {
    this.baseline.set(this.model());
    void this.router.navigate(to);
  }

  protected money(value: number): string {
    return formatMoney(this.language.intlLocale(), value);
  }
}

const quantityInvalid = $localize`:@@purchase.quantityInvalid:اكتب كمية أكبر من صفر، و٣ أرقام بعد العلامة بالكتير.`;
const priceInvalid = $localize`:@@purchase.priceInvalid:اكتب سعر الشراء، ورقمين بعد العلامة بالكتير. البضاعة المجانية سعرها صفر.`;

/** Empty = no discount. */
function discountError(type: DiscountType, text: string, tooBig: boolean): { readonly kind: string; readonly message: string } | null {
  if (!cleanNumber(text)) {
    return null;
  }
  if (type === 'Percent') {
    return isPercent(text) ? null : { kind: 'percent', message: $localize`:@@purchase.percentInvalid:نسبة من صفر لـ ١٠٠.` };
  }
  if (!isMoney(text)) {
    return { kind: 'amount', message: $localize`:@@journal.amountInvalid:رقم موجب، ورقمين بعد العلامة بالكتير.` };
  }
  return tooBig ? { kind: 'tooBig', message: $localize`:@@purchase.discountTooBig:الخصم أكبر من المبلغ نفسه.` } : null;
}

function tooLong(max: number): string {
  return $localize`:@@journal.tooLong:طويل أوي: ${max}:max: حرف بالكتير.`;
}
