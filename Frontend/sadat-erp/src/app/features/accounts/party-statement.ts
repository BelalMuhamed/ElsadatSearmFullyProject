import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { ApiClient } from '../../core/api/api-client';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AccountingPermissions } from '../../core/permissions/permission-codes';
import { ExportDialog, ExportRequest } from '../../shared/export';
import { openPdf } from '../../shared/export/open-pdf';
import { formatMoney } from '../../shared/pipes/format.pipes';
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
import { AccountStatement, StatementLine } from './accounts.models';

/** The key of «رصيد أول المدة», the row the first page starts with; entry ids start at 1. */
const OPENING_ROW = 0;

/** A posted line, or the opening balance above the first page's lines. */
type StatementRow = Pick<StatementLine, 'entryId' | 'description' | 'balance'> & Partial<StatementLine>;

/**
 * «كشف الحساب» inside a party's file (screen 27; the supplier's file next): the statement of their
 * own chart account, oldest first, with the balance after each line. `path` is the party's endpoint
 * (`customers/7/statement`), so the party's permissions apply, not the chart's. `from`, `to` and
 * `page` live in the URL; without dates the server answers the current month.
 */
@Component({
  selector: 'sr-party-statement',
  imports: [Button, CellDef, FilterDates, RouterLink, Table, TableHead],
  templateUrl: './party-statement.html',
  styleUrl: './party-statement.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PartyStatement {
  private readonly api = inject(ApiClient);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly document = inject(DOCUMENT);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });

  readonly path = input.required<string>();
  /** The party's name, for the title of the file. */
  readonly name = input.required<string>();
  readonly canExport = input(false);

  protected readonly today = today();
  private readonly to = computed(() => this.query().get('to'));
  /** With «لحد» alone, its own month: the server's default start may be after it, which it refuses. */
  private readonly from = computed(() => {
    const to = this.to();
    return this.query().get('from') || (to ? firstOfMonth(to) : null);
  });
  protected readonly page = computed(() => this.number('page') ?? 1);
  protected readonly pageSize = computed(() => {
    const size = this.number('pageSize');
    return size !== null && PAGE_SIZES.includes(size) ? size : DEFAULT_PAGE_SIZE;
  });

  private readonly loaded = rxResource({
    params: () => ({ path: this.path(), query: { from: this.from(), to: this.to(), page: this.page(), pageSize: this.pageSize() } }),
    stream: ({ params }) => this.api.get<AccountStatement>(params.path, params.query),
  });
  protected readonly loading = this.loaded.isLoading;
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly statement = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  /** The days in effect: the URL's, else the ones the server chose. */
  protected readonly shownFrom = computed(() => this.from() || (this.statement()?.from ?? null));
  protected readonly shownTo = computed(() => this.to() || (this.statement()?.to ?? null));

  protected readonly rows = computed<readonly StatementRow[]>(() => {
    const statement = this.statement();
    if (!statement) {
      return [];
    }
    const opening: StatementRow = {
      entryId: OPENING_ROW,
      entryDate: statement.from,
      description: $localize`:@@stockCard.opening:رصيد أول المدة`,
      balance: statement.openingBalance,
    };
    return statement.lines.page === 1 ? [opening, ...statement.lines.items] : statement.lines.items;
  });
  protected readonly rowKey = (row: StatementRow) => `${row.entryId}-${row.balance}`;
  protected readonly rowTone = (row: StatementRow): RowTone => (this.isOpening(row) ? 'grp' : '');
  /** The whole period's sums, whatever the page. */
  protected readonly totals = computed(() => {
    const statement = this.statement();
    return statement && { debit: statement.totalDebit, credit: statement.totalCredit, balance: statement.closingBalance };
  });

  protected readonly title = computed(() => $localize`:@@statement.title:كشف حساب ${this.name()}:name:`);
  protected readonly columns: readonly TableColumn<StatementRow>[] = [
    { key: 'entryDate', header: $localize`:@@statement.date:التاريخ`, width: '130px' },
    { key: 'entryNumber', header: $localize`:@@statement.entry:رقم القيد`, width: '110px' },
    { key: 'description', header: $localize`:@@statement.description:البيان` },
    { key: 'source', header: $localize`:@@statement.source:المصدر`, value: (row) => row.sourceName ?? '', width: '130px' },
    { key: 'debit', header: $localize`:@@statement.debit:مدين`, kind: 'money', width: '110px' },
    { key: 'credit', header: $localize`:@@statement.credit:دائن`, kind: 'money', width: '110px' },
    { key: 'balance', header: $localize`:@@statement.balance:الرصيد`, kind: 'money', width: '120px' },
  ];

  protected readonly canOpenEntry = computed(() => this.auth.can(AccountingPermissions.journalView));
  protected readonly printing = signal(false);

  protected isOpening(row: StatementRow): boolean {
    return row.entryId === OPENING_ROW;
  }

  protected day(value: string | undefined): string {
    return formatDay(this.language.intlLocale(), value);
  }

  protected money(value: number | undefined): string {
    return formatMoney(this.language.intlLocale(), value);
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

  /** The dates shown, so the export and the print cover exactly what is on screen. */
  private range(): { from: string; to: string } | null {
    const statement = this.statement();
    return statement && { from: statement.from, to: statement.to };
  }

  protected export(): void {
    const range = this.range();
    const total = this.statement()?.lines.totalCount;
    if (!range || total === undefined) {
      return;
    }
    const request: ExportRequest = {
      title: this.title(),
      path: `${this.path()}/export`,
      fileNamePrefix: 'account-statement',
      columns: this.columns as readonly TableColumn<never>[],
      filters: range,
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
    const range = this.range();
    if (!range || this.printing()) {
      return;
    }
    this.printing.set(true);
    try {
      await openPdf(this.document, this.api.download(`${this.path()}/print`, range));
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
