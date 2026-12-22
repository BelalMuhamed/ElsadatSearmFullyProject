import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { map, of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AccountingPermissions } from '../../core/permissions/permission-codes';
import { ExportButton, ExportChoice } from '../../shared/export';
import { createListQuery } from '../../shared/list/list-query';
import { formatMoney } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  Chip,
  Combobox,
  ComboboxOption,
  ComboboxSearch,
  Crumb,
  FilterBar,
  FilterDates,
  FilterOption,
  FilterSelect,
  PageHeader,
  Search,
  Table,
  TableColumn,
  formatDay,
  today,
} from '../../shared/ui';
import { AccountsService } from '../accounts/accounts.service';
import { JournalEntryRow, JournalSource } from './journal.models';
import { JOURNAL_ENTRIES_PATH } from './journal.service';

/** The filters the list keeps in its URL (D58, contract M3 §2.3). */
const filterKeys = ['from', 'to', 'status', 'source', 'manualType', 'accountId', 'search'] as const;

/** Where an entry can come from, as the filter offers them. */
const sources: readonly { readonly value: JournalSource; readonly label: string }[] = [
  { value: 'Manual', label: $localize`:@@journal.source.manual:يدوي` },
  { value: 'SalesInvoice', label: $localize`:@@journal.source.salesInvoice:فاتورة بيع` },
  { value: 'SalesReturn', label: $localize`:@@journal.source.salesReturn:مرتجع بيع` },
  { value: 'PurchaseInvoice', label: $localize`:@@journal.source.purchaseInvoice:فاتورة شراء` },
  { value: 'PurchaseReturn', label: $localize`:@@journal.source.purchaseReturn:مرتجع شراء` },
  { value: 'Receipt', label: $localize`:@@journal.source.receipt:سند قبض` },
  { value: 'Payment', label: $localize`:@@journal.source.payment:سند صرف` },
  { value: 'Expense', label: $localize`:@@journal.source.expense:مصروف` },
  { value: 'Payroll', label: $localize`:@@journal.source.payroll:مرتبات` },
  { value: 'EmployeeLoan', label: $localize`:@@journal.source.loan:قرض موظف` },
  { value: 'Custody', label: $localize`:@@journal.source.custody:عهدة` },
  { value: 'StockCount', label: $localize`:@@journal.source.stockCount:جرد` },
  { value: 'OpeningStock', label: $localize`:@@journal.source.openingStock:رصيد افتتاحي` },
  { value: 'OpeningBalance', label: $localize`:@@journal.source.openingBalance:أرصدة افتتاحية` },
  { value: 'Gifts', label: $localize`:@@journal.source.gifts:هدايا` },
];

/**
 * «القيود اليومية» — every entry, manual and system, newest first (D108: not in the design, on our
 * list pattern). Opens on the current month (D111). A row opens screen 38 (D119).
 */
@Component({
  selector: 'sr-journal-list-page',
  imports: [Button, CellDef, Chip, Combobox, ExportButton, FilterBar, FilterDates, FilterSelect, PageHeader, RouterLink, Search, Table],
  templateUrl: './journal-list-page.html',
  styleUrl: './journal-list-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class JournalListPage {
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly accounts = inject(AccountsService);

  protected readonly list = createListQuery<JournalEntryRow>({ path: JOURNAL_ENTRIES_PATH, filters: filterKeys });

  protected readonly title = $localize`:@@nav.accounts.journal:القيود اليومية`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.accounts:الحسابات` }, { label: this.title }];
  protected readonly canCreate = computed(() => this.auth.can(AccountingPermissions.journalCreate));
  protected readonly canExport = computed(() => this.auth.can(AccountingPermissions.journalExport));
  protected readonly today = today();

  protected readonly statusOptions: readonly FilterOption[] = [
    { value: 'Draft', label: $localize`:@@journal.draft:مسودة` },
    { value: 'Posted', label: $localize`:@@journal.postedChip:مرحّل` },
  ];
  protected readonly sourceOptions: readonly FilterOption[] = sources;
  protected readonly typeOptions: readonly FilterOption[] = [
    { value: 'OperatingExpenses', label: $localize`:@@journal.type.operating:مصروفات تشغيل` },
    { value: 'Adjustment', label: $localize`:@@journal.type.adjustment:تسوية` },
    { value: 'Opening', label: $localize`:@@journal.type.opening:قيد افتتاحي` },
  ];

  protected readonly columns: readonly TableColumn<JournalEntryRow>[] = [
    { key: 'entryNumber', header: $localize`:@@journal.col.number:الرقم`, width: '110px' },
    { key: 'entryDate', header: $localize`:@@journal.date:التاريخ`, width: '120px' },
    { key: 'source', header: $localize`:@@journal.col.source:المصدر`, width: '150px' },
    { key: 'description', header: $localize`:@@journal.description:البيان` },
    { key: 'referenceNo', header: $localize`:@@journal.referenceShort:رقم المرجع`, kind: 'code', width: '120px' },
    { key: 'total', header: $localize`:@@journal.total:الإجمالي`, kind: 'money', width: '120px' },
    { key: 'status', header: $localize`:@@journal.col.status:الحالة`, width: '130px' },
    { key: 'createdBy', header: $localize`:@@journal.col.createdBy:عمله مين`, value: (row) => row.createdByName ?? '', width: '140px' },
  ];

  /** The export's two shapes (contract M3 §2.3). */
  protected readonly layout: ExportChoice = {
    key: 'layout',
    label: $localize`:@@journal.exportLayout:كل سطر في الملف`,
    options: [
      { value: 'Entries', label: $localize`:@@journal.layoutEntries:قيد` },
      { value: 'Lines', label: $localize`:@@journal.layoutLines:سطر قيد` },
    ],
    value: 'Entries',
  };

  protected readonly rowKey = (row: JournalEntryRow) => row.id;

  // ---- The account filter (D118) --------------------------------------------------------------

  protected readonly searchAccounts: ComboboxSearch = (term) =>
    this.accounts.choices('Posting', term || null);

  /** The account in the URL, with its code and name (read once for a shared link). */
  private readonly accountInUrl = rxResource({
    params: () => Number(this.list.filter('accountId')) || null,
    stream: ({ params: id }) =>
      id
        ? this.accounts.lookup('Posting', null, id).pipe(
            map((options) => options.find((option) => option.id === id)),
            map((option): ComboboxOption | null => (option ? { id: option.id, code: option.code, label: option.name } : null)),
          )
        : of(null),
  });
  protected readonly account = computed(() => (this.accountInUrl.hasValue() ? this.accountInUrl.value() : null));

  protected pickAccount(option: ComboboxOption | null): void {
    void this.list.setFilter('accountId', option ? String(option.id) : null);
  }

  protected setDates(key: 'from' | 'to', day: string | null): void {
    void this.list.setFilter(key, day);
  }

  protected day(value: string): string {
    return formatDay(this.language.intlLocale(), value);
  }

  protected money(value: number): string {
    return formatMoney(this.language.intlLocale(), value);
  }

  protected sourceText(row: JournalEntryRow): string {
    return row.manualTypeName ? `${row.sourceName ?? ''} · ${row.manualTypeName}` : (row.sourceName ?? '—');
  }
}
