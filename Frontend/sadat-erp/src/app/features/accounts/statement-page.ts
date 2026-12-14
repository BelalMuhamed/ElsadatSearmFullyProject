import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { firstValueFrom, map } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AccountingPermissions } from '../../core/permissions/permission-codes';
import { ExportDialog, ExportRequest } from '../../shared/export';
import { formatMoney } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  Combobox,
  ComboboxOption,
  ComboboxSearch,
  Crumb,
  FilterBar,
  FilterDates,
  Kpi,
  ModalService,
  PageHeader,
  State,
  Table,
  TableColumn,
  ToastService,
  DEFAULT_PAGE_SIZE,
  PAGE_SIZES,
  formatDay,
  today,
} from '../../shared/ui';
import { StatementLine } from './accounts.models';
import { AccountsService } from './accounts.service';

/** A whole number above zero from the URL, or null. */
function positive(value: string | null): number | null {
  const parsed = Number(value);
  return value !== null && Number.isInteger(parsed) && parsed > 0 ? parsed : null;
}

/**
 * «عرض الحركة» — an account's statement (D108, D120): opening balance, every posted line with the
 * running balance (right on any page, C14), the totals and the closing balance. A parent sums the
 * accounts under it and each line names its own. `from`/`to`/`page` live in the URL; without
 * dates the server shows the current month. Export (Excel/PDF) and «اطبع A4».
 */
@Component({
  selector: 'sr-statement-page',
  imports: [Button, CellDef, Combobox, FilterBar, FilterDates, Kpi, PageHeader, RouterLink, State, Table],
  templateUrl: './statement-page.html',
  styleUrl: './statement-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatementPage {
  private readonly accounts = inject(AccountsService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);

  /** The route's `:id`. */
  readonly id = input.required<string>();

  private readonly query = toSignal(this.route.queryParamMap, { requireSync: true });
  private readonly accountId = computed(() => positive(this.id()));
  protected readonly from = computed(() => this.query().get('from') || null);
  protected readonly to = computed(() => this.query().get('to') || null);
  protected readonly page = computed(() => positive(this.query().get('page')) ?? 1);
  protected readonly pageSize = computed(() => {
    const size = positive(this.query().get('pageSize'));
    return size !== null && PAGE_SIZES.includes(size) ? size : DEFAULT_PAGE_SIZE;
  });

  protected readonly canExport = computed(() => this.auth.can(AccountingPermissions.accountsExport));
  protected readonly today = today();
  protected readonly printing = signal(false);

  private readonly loaded = rxResource({
    // No request for an id that isn't one: the page says «not found» by itself.
    params: () => {
      const id = this.accountId();
      return id ? { id, from: this.from(), to: this.to(), page: this.page(), pageSize: this.pageSize() } : undefined;
    },
    stream: ({ params }) =>
      this.accounts.statement(params.id, {
        ...(params.from ? { from: params.from } : {}),
        ...(params.to ? { to: params.to } : {}),
        page: params.page,
        pageSize: params.pageSize,
      }),
  });
  protected readonly loading = this.loaded.isLoading;
  /** The last answer stays on screen while the next page loads. */
  protected readonly statement = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() =>
    this.accountId() === null
      ? new ApiError(404, 'Common.NotFound', $localize`:@@statement.notFound:الحساب ده مش موجود.`)
      : resourceError(this.loaded.error()),
  );

  protected readonly title = computed(() => {
    const account = this.statement()?.account;
    return account ? $localize`:@@statement.title:كشف حساب ${account.name}:name:` : $localize`:@@route.accountStatement:كشف حساب`;
  });
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.accounts:الحسابات` },
    { label: $localize`:@@nav.accounts.chart:شجرة الحسابات`, link: `/accounts/chart?id=${this.id()}` },
    { label: $localize`:@@route.accountStatement:كشف حساب` },
  ]);
  protected readonly sub = computed(() => {
    const statement = this.statement();
    if (!statement) {
      return '';
    }
    const nature = statement.account.nature === 'Debit' ? $localize`:@@statement.debitNature:طبيعته مدين` : $localize`:@@statement.creditNature:طبيعته دائن`;
    const range = `${this.day(statement.from)} – ${this.day(statement.to)}`;
    return statement.account.isLeaf
      ? `${nature} · ${range}`
      : `${nature} · ${range} · ${$localize`:@@statement.withChildren:بكل الحسابات اللي تحته`}`;
  });

  /** The account in the picker. */
  protected readonly account = computed<ComboboxOption | null>(() => {
    const account = this.statement()?.account;
    return account ? { id: account.id, code: account.code, label: account.name } : null;
  });

  protected readonly columns = computed<readonly TableColumn<StatementLine>[]>(() => [
    { key: 'entryDate', header: $localize`:@@statement.date:التاريخ`, width: '120px' },
    { key: 'entryNumber', header: $localize`:@@statement.entry:رقم القيد`, width: '110px' },
    ...(this.statement()?.account.isLeaf === false
      ? [{ key: 'account', header: $localize`:@@statement.account:الحساب`, width: '200px' } as TableColumn<StatementLine>]
      : []),
    { key: 'description', header: $localize`:@@statement.description:البيان` },
    { key: 'source', header: $localize`:@@statement.source:المصدر`, value: (line) => line.sourceName ?? '', width: '120px' },
    { key: 'debit', header: $localize`:@@statement.debit:مدين`, kind: 'money', width: '110px' },
    { key: 'credit', header: $localize`:@@statement.credit:دائن`, kind: 'money', width: '110px' },
    { key: 'balance', header: $localize`:@@statement.balance:الرصيد`, kind: 'money', width: '120px' },
  ]);
  protected readonly lineKey = (line: StatementLine) => `${line.entryId}-${line.accountCode}-${line.balance}`;

  protected readonly searchAccounts: ComboboxSearch = (term) =>
    this.accounts.lookup('Posting', term || null).pipe(map((options) => options.map((option) => ({ id: option.id, code: option.code, label: option.name }))));

  protected day(value: string): string {
    return formatDay(this.language.intlLocale(), value);
  }

  protected money(value: number): string {
    return formatMoney(this.language.intlLocale(), value);
  }

  protected reload(): void {
    this.loaded.reload();
  }

  /** Another account: the same dates, page 1. */
  protected pickAccount(option: ComboboxOption | null): void {
    if (option && option.id !== this.accountId()) {
      void this.router.navigate(['/accounts/statement', option.id], { queryParams: { from: this.from(), to: this.to() } });
    }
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

  private navigate(params: Params): void {
    void this.router.navigate([], { relativeTo: this.route, queryParams: params, queryParamsHandling: 'merge', replaceUrl: true });
  }

  /** The dates shown, so the export and the print cover exactly what is on screen. */
  private range(): { from?: string; to?: string } {
    const statement = this.statement();
    return statement ? { from: statement.from, to: statement.to } : {};
  }

  protected export(): void {
    const statement = this.statement();
    if (!statement) {
      return;
    }
    const total = statement.lines.totalCount;
    const request: ExportRequest = {
      title: this.title(),
      path: `accounts/${statement.account.id}/statement/export`,
      fileNamePrefix: 'account-statement',
      columns: this.columns() as readonly TableColumn<never>[],
      filters: this.range(),
      page: 1,
      pageSize: total,
      pageCount: total,
      total,
      selection: [],
      whole: true,
    };
    this.modal.open<boolean, ExportRequest>(ExportDialog, { data: request });
  }

  /** «اطبع A4»: the PDF opens in a new tab, ready for the browser's print. */
  protected async print(): Promise<void> {
    const id = this.accountId();
    if (!id || this.printing()) {
      return;
    }
    // Opened before the wait, so the browser doesn't block it as a popup.
    const tab = this.document.defaultView?.open('', '_blank');
    this.printing.set(true);
    try {
      const file = await firstValueFrom(this.accounts.printStatement(id, this.range()));
      const url = URL.createObjectURL(file.blob);
      if (tab) {
        tab.location.href = url;
      }
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (failure: unknown) {
      tab?.close();
      if (!(failure instanceof ApiError)) {
        throw failure;
      }
      this.toast.error(failure.message);
    } finally {
      this.printing.set(false);
    }
  }
}
