import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FieldTree, FormField, TreeValidationResult, ValidationError, applyEach, form, maxLength, required, submit, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom, map, of } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AccountingPermissions } from '../../core/permissions/permission-codes';
import { errorOf } from '../../shared/forms/forms';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { SrWhenPipe, formatMoney } from '../../shared/pipes/format.pipes';
import {
  Button,
  Card,
  Chip,
  Combobox,
  ComboboxSearch,
  ConfirmService,
  Crumb,
  DateInput,
  Field,
  InputControl,
  Note,
  PageHeader,
  Skeleton,
  State,
  ToastService,
  formatDay,
  today,
} from '../../shared/ui';
import { AccountsService } from '../accounts/accounts.service';
import { conflictCode } from '../company/company.models';
import {
  EntryForm,
  LineForm,
  balanceOf,
  emptyEntry,
  emptyLine,
  isAmount,
  isBlank,
  lineErrorKey,
  toEntryForm,
  toPiasters,
  toRequest,
} from './journal-form';
import {
  DESCRIPTION_MAX,
  JournalEntryDetail,
  JournalErrors,
  LINE_DESCRIPTION_MAX,
  MAX_JOURNAL_LINES,
  ManualType,
  REFERENCE_MAX,
  REVERSE_REASON_MAX,
  SavedJournalEntry,
} from './journal.models';
import { JournalService } from './journal.service';

const sameForm = (a: EntryForm | null, b: EntryForm | null) => JSON.stringify(strip(a)) === JSON.stringify(strip(b));
/** The row keys don't count as a change. */
const strip = (value: EntryForm | null) =>
  value && { ...value, lines: value.lines.map((line) => [line.account?.id ?? null, line.description, line.debit, line.credit]) };

/** The entry's kinds, in the design's order. */
const manualTypes: readonly { readonly value: ManualType; readonly label: string }[] = [
  { value: 'OperatingExpenses', label: $localize`:@@journal.type.operating:مصروفات تشغيل` },
  { value: 'Adjustment', label: $localize`:@@journal.type.adjustment:تسوية` },
  { value: 'Opening', label: $localize`:@@journal.type.opening:قيد افتتاحي` },
];

/**
 * Screen 38 — a manual journal entry (M3-S5, contract M3 §2.3). `/accounts/journal/new` writes a
 * new one; `/accounts/journal/{id}` edits a draft, or shows a posted or system entry read-only
 * (D119) with «اعكس القيد» for a posted manual one (D110). The balance card follows what is typed
 * and says the difference only (D121).
 */
@Component({
  selector: 'sr-entry-page',
  imports: [Button, Card, Chip, Combobox, DateInput, Field, FormField, InputControl, Note, PageHeader, RouterLink, Skeleton, SrWhenPipe, State],
  templateUrl: './entry-page.html',
  styleUrl: './entry-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EntryPage implements HasUnsavedChanges {
  private readonly journal = inject(JournalService);
  private readonly accounts = inject(AccountsService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  /** The route's `:id`; absent on `/accounts/journal/new`. */
  readonly id = input<string>();

  protected readonly today = today();
  protected readonly manualTypes = manualTypes;
  protected readonly maxLines = MAX_JOURNAL_LINES;
  protected readonly errorOf = errorOf;

  private readonly entryId = computed(() => {
    const id = Number(this.id());
    return Number.isInteger(id) && id > 0 ? id : null;
  });
  protected readonly isNew = computed(() => this.id() === undefined);

  protected readonly canCreate = computed(() => this.auth.can(AccountingPermissions.journalCreate));
  protected readonly canPostPermission = computed(() => this.auth.can(AccountingPermissions.journalPost));

  // ---- What is on the server -----------------------------------------------------------------

  private readonly loaded = rxResource({
    params: () => ({ id: this.entryId(), isNew: this.isNew() }),
    stream: ({ params }) => (params.id ? this.journal.detail(params.id) : of(null)),
  });
  protected readonly entry = linkedSignal<JournalEntryDetail | null>(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly loadError = computed(() => {
    if (!this.isNew() && this.entryId() === null) {
      return new ApiError(404, 'Common.NotFound', $localize`:@@journal.notFound:القيد ده مش موجود.`);
    }
    return resourceError(this.loaded.error());
  });
  protected readonly ready = computed(() => this.isNew() || this.entry() !== null);
  /** A draft the user may change; a new entry too. */
  protected readonly editable = computed(() => this.isNew() || (this.entry()?.canEdit ?? false));

  protected readonly title = computed(() => {
    const entry = this.entry();
    if (this.isNew()) {
      return $localize`:@@journal.newTitle:قيد يدوي جديد`;
    }
    if (!entry) {
      return $localize`:@@journal.entryTitle:قيد يومية`;
    }
    return entry.entryNumber
      ? $localize`:@@journal.numberedTitle:القيد ${entry.entryNumber}:number:`
      : $localize`:@@journal.draftTitle:مسودة قيد · ${this.day(entry.entryDate)}:date:`;
  });
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.accounts:الحسابات` },
    { label: $localize`:@@nav.accounts.journal:القيود اليومية`, link: '/accounts/journal' },
    { label: this.isNew() ? $localize`:@@journal.newCrumb:قيد جديد` : (this.entry()?.entryNumber ?? $localize`:@@journal.draft:مسودة`) },
  ]);

  // ---- The form ------------------------------------------------------------------------------

  /** What the form started from: the saved draft, or an empty entry dated today. */
  private readonly baseline = linkedSignal<EntryForm | null>(() => {
    const entry = this.entry();
    return this.isNew() ? emptyEntry(this.today) : entry?.canEdit ? toEntryForm(entry) : null;
  });
  protected readonly model = linkedSignal<EntryForm>(() => this.baseline() ?? emptyEntry(this.today));
  protected readonly dirty = computed(() => this.editable() && this.baseline() !== null && !sameForm(this.model(), this.baseline()));
  protected readonly error = signal<ApiError | null>(null);
  /** «رحّل القيد» or «احفظ كمسودة»: which one is running. */
  protected readonly busy = signal<'post' | 'draft' | 'delete' | 'reverse' | null>(null);

  /**
   * Set by the first save: a line's missing account or amount shows only from then on, so a line
   * doesn't turn red while it is being filled.
   */
  private readonly tried = signal(false);

  protected readonly form = form(this.model, (path) => {
    required(path.entryDate, { message: $localize`:@@journal.dateRequired:اختار تاريخ القيد.` });
    validate(path.entryDate, ({ value }) =>
      value() && value()! > today() ? { kind: 'future', message: $localize`:@@journal.futureDate:التاريخ مينفعش يبقى بعد النهارده.` } : null,
    );
    required(path.manualType, { message: $localize`:@@journal.typeRequired:اختار نوع المرجع.` });
    validate(path.description, ({ value }) =>
      value().trim() ? null : { kind: 'required', message: $localize`:@@journal.descriptionRequired:اكتب البيان.` },
    );
    maxLength(path.description, DESCRIPTION_MAX, { message: tooLong(DESCRIPTION_MAX) });
    maxLength(path.referenceNo, REFERENCE_MAX, { message: tooLong(REFERENCE_MAX) });
    applyEach(path.lines, (line) => {
      maxLength(line.description, LINE_DESCRIPTION_MAX, { message: tooLong(LINE_DESCRIPTION_MAX) });
      const amount = { kind: 'amount', message: $localize`:@@journal.amountInvalid:رقم موجب، ورقمين بعد العلامة بالكتير.` };
      validate(line.debit, ({ value }) => (isAmount(value()) ? null : amount));
      validate(line.credit, ({ value }) => (isAmount(value()) ? null : amount));
      validate(line.account, ({ value, valueOf }) =>
        this.tried() && !value() && !isBlank(valueOf(line))
          ? { kind: 'required', message: $localize`:@@journal.accountRequired:اختار الحساب.` }
          : null,
      );
      validate(line.debit, ({ valueOf }) =>
        this.tried() && valueOf(line.account) && !toPiasters(valueOf(line.debit)) && !toPiasters(valueOf(line.credit))
          ? { kind: 'oneSide', message: $localize`:@@journal.amountRequired:اكتب المبلغ في المدين أو الدائن.` }
          : null,
      );
    });
  });

  // ---- The balance card (D121) ---------------------------------------------------------------

  /** Live while editing; the saved totals when read-only. */
  protected readonly balance = computed(() => {
    const entry = this.entry();
    if (!this.editable() && entry) {
      return { debit: entry.totalDebit, credit: entry.totalCredit, difference: entry.totalDebit - entry.totalCredit, filled: entry.lines.length };
    }
    return balanceOf(this.model().lines);
  });
  /** The difference without its sign. */
  protected readonly gap = computed(() => Math.abs(this.balance().difference));
  protected readonly balanced = computed(() => this.balance().difference === 0 && this.balance().debit > 0);
  protected readonly balanceText = computed(() => {
    const { difference, debit } = this.balance();
    if (difference > 0) {
      return $localize`:@@journal.debitBigger:المدين أكبر من الدائن بـ ${this.money(difference)}:amount: ج.م`;
    }
    if (difference < 0) {
      return $localize`:@@journal.creditBigger:الدائن أكبر من المدين بـ ${this.money(-difference)}:amount: ج.م`;
    }
    return debit > 0
      ? $localize`:@@journal.balancedText:المدين بيساوي الدائن.`
      : $localize`:@@journal.emptyBalance:اكتب المبالغ في السطور.`;
  });

  /** Why «رحّل القيد» is locked now; empty = it may be posted. */
  protected readonly postBlockedReason = computed(() => {
    if (!this.canPostPermission()) {
      return $localize`:@@journal.noPostPermission:ملكش صلاحية ترحيل القيود.`;
    }
    if (this.balance().filled < 2) {
      return $localize`:@@journal.tooFewLines:محتاج سطرين على الأقل فيهم مبالغ.`;
    }
    if (!this.balanced()) {
      return $localize`:@@journal.unbalancedReason:مقفول لحد ما المدين يساوي الدائن`;
    }
    return '';
  });
  protected readonly addLineBlockedReason = computed(() =>
    this.model().lines.length >= MAX_JOURNAL_LINES ? $localize`:@@journal.maxLines:${MAX_JOURNAL_LINES}:max: سطر بالكتير في القيد.` : '',
  );

  /** The accounts a line can take: active sub-accounts (contract M3 §2.4), searched on the server (D118). */
  protected readonly searchAccounts: ComboboxSearch = (term) =>
    this.accounts.lookup('Posting', term || null).pipe(map((options) => options.map((option) => ({ id: option.id, code: option.code, label: option.name }))));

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
    this.loaded.reload();
  }

  protected money(value: number): string {
    return formatMoney(this.language.intlLocale(), value);
  }

  protected day(value: string): string {
    return formatDay(this.language.intlLocale(), value);
  }

  protected lineField(index: number): FieldTree<LineForm> {
    return this.form.lines[index];
  }

  // ---- Lines ---------------------------------------------------------------------------------

  protected addLine(): void {
    if (!this.addLineBlockedReason()) {
      this.model.update((value) => ({ ...value, lines: [...value.lines, emptyLine()] }));
    }
  }

  protected removeLine(index: number): void {
    this.model.update((value) => ({ ...value, lines: value.lines.filter((_, i) => i !== index) }));
  }

  /** Typing an amount on one side empties the other (a line is debit or credit). */
  protected typedAmount(index: number, side: 'debit' | 'credit', event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    const other = side === 'debit' ? 'credit' : 'debit';
    this.model.update((value) => ({
      ...value,
      lines: value.lines.map((line, i) => (i === index ? { ...line, [side]: text, ...(text.trim() ? { [other]: '' } : {}) } : line)),
    }));
  }

  // ---- Actions -------------------------------------------------------------------------------

  protected async saveDraft(): Promise<void> {
    await this.send(false);
  }

  protected async post(): Promise<void> {
    if (!this.postBlockedReason()) {
      await this.send(true);
    }
  }

  private async send(post: boolean): Promise<void> {
    this.busy.set(post ? 'post' : 'draft');
    this.tried.set(true);
    try {
      await submit(this.form, () => this.save(post));
    } finally {
      this.busy.set(null);
    }
  }

  private async save(post: boolean): Promise<TreeValidationResult> {
    const { body, sent } = toRequest(this.model(), post);
    const entry = this.entry();
    this.error.set(null);
    try {
      const saved = await firstValueFrom(
        entry ? this.journal.update(entry.id, body, entry.rowVersion) : this.journal.add(body),
      );
      this.done(saved, post);
      return undefined;
    } catch (failure: unknown) {
      if (!(failure instanceof ApiError)) {
        throw failure;
      }
      return this.failed(failure, sent);
    }
  }

  /** Saved: the form is clean again, and the page shows the entry from the server. */
  private done(saved: SavedJournalEntry, posted: boolean): void {
    this.baseline.set(this.model());
    this.toast.success(
      posted
        ? $localize`:@@journal.posted:القيد ${saved.entryNumber}:number: اترحّل والأرصدة اتغيّرت.`
        : $localize`:@@journal.draftSaved:القيد اتحفظ مسودة.`,
    );
    if (this.entryId() === saved.id) {
      this.loaded.reload();
    } else {
      void this.router.navigate(['/accounts/journal', saved.id], { replaceUrl: true });
    }
  }

  /** A field error under its field (lines too); 409 asks to reload; the rest on top. */
  private async failed(failure: ApiError, sent: readonly number[]): Promise<ValidationError.WithFieldTree[]> {
    if (failure.code === conflictCode || failure.code === JournalErrors.notDraft) {
      await this.conflict();
      return [];
    }
    const errors: ValidationError.WithFieldTree[] = [];
    const top: string[] = [];
    for (const [key, messages] of Object.entries(failure.fieldErrors)) {
      const message = messages.join(' ');
      const line = lineErrorKey(key);
      const index = line ? sent[line.line] : undefined;
      if (line && index !== undefined) {
        errors.push({ kind: 'server', message, fieldTree: this.form.lines[index][line.field] });
      } else if (key === 'entryDate' || key === 'manualType' || key === 'description' || key === 'referenceNo') {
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
      title: $localize`:@@journal.conflictTitle:حد تاني غيّر القيد ده`,
      message: $localize`:@@journal.conflictText:اتعدّل أو اترحّل بعد ما فتحته. حمّل النسخة الجديدة؛ تعديلاتك اللي متحفظتش هتروح.`,
      confirmLabel: $localize`:@@userPermissions.conflictReload:حمّل النسخة الجديدة`,
    });
    if (sure) {
      this.baseline.set(this.model());
      this.loaded.reload();
    }
  }

  protected async deleteDraft(): Promise<void> {
    const entry = this.entry();
    if (!entry) {
      return;
    }
    const sure = await this.confirm.ask({
      title: $localize`:@@journal.deleteTitle:تمسح المسودة دي؟`,
      message: $localize`:@@journal.deleteText:هتتمسح بسطورها خالص، ومفيش رقم قيد بيضيع لأنها لسه ملهاش رقم.`,
      confirmLabel: $localize`:@@journal.deleteConfirm:امسح المسودة`,
      danger: true,
    });
    if (!sure) {
      return;
    }
    this.busy.set('delete');
    try {
      await firstValueFrom(this.journal.remove(entry.id));
      this.baseline.set(this.model());
      this.toast.success($localize`:@@journal.deleted:المسودة اتمسحت.`);
      void this.router.navigate(['/accounts/journal']);
    } catch (failure: unknown) {
      if (!(failure instanceof ApiError)) {
        throw failure;
      }
      this.toast.error(failure.message);
    } finally {
      this.busy.set(null);
    }
  }

  protected async reverse(): Promise<void> {
    const entry = this.entry();
    if (!entry?.canReverse) {
      return;
    }
    const reason = await this.confirm.askReason({
      title: $localize`:@@journal.reverseTitle:تعكس القيد ${entry.entryNumber}:number:؟`,
      consequences: [
        $localize`:@@journal.reverseEffect1:هيتعمل قيد جديد مرحّل بنفس السطور معكوسة، بتاريخ النهارده.`,
        $localize`:@@journal.reverseEffect2:القيد ده بيفضل زي ما هو، والاتنين بيشاوروا على بعض. مينفعش يتعكس تاني.`,
      ],
      confirmLabel: $localize`:@@journal.reverseConfirm:اعكس القيد`,
      reasonMaxLength: REVERSE_REASON_MAX,
      danger: true,
    });
    if (!reason) {
      return;
    }
    this.busy.set('reverse');
    try {
      const reversal = await firstValueFrom(this.journal.reverse(entry.id, reason));
      this.toast.success($localize`:@@journal.reversed:اتعمل القيد العكسي ${reversal.entryNumber}:number:.`);
      void this.router.navigate(['/accounts/journal', reversal.id]);
    } catch (failure: unknown) {
      if (!(failure instanceof ApiError)) {
        throw failure;
      }
      this.toast.error(failure.message);
      this.loaded.reload();
    } finally {
      this.busy.set(null);
    }
  }

  /** The kind's name; a system entry has none. */
  protected typeLabel(entry: JournalEntryDetail): string {
    return manualTypes.find((type) => type.value === entry.manualType)?.label ?? '—';
  }
}

function tooLong(max: number): string {
  return $localize`:@@journal.tooLong:طويل أوي: ${max}:max: حرف بالكتير.`;
}
