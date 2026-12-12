import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ApiError } from '../../core/api/api.models';
import { ExportButton } from '../../shared/export';
import { ImportPreview, ImportReview, ImportRow, ImportUpload } from '../../shared/import';
import { ListQuery } from '../../shared/list/list-query';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  Chip,
  FilterBar,
  FilterOption,
  FilterSelect,
  FilterDates,
  FilterToggle,
  RowKey,
  Search,
  Seg,
  SegOption,
  Stepper,
  Table,
  TableColumn,
  TableNote,
  ToastService,
  Toasts,
  Tone,
} from '../../shared/ui';
import { DEFAULT_PAGE_SIZE } from '../../shared/ui/table/table.models';

interface DemoInvoice {
  readonly id: number;
  readonly number: string;
  readonly customer: string;
  readonly customerSub: string;
  readonly date: string;
  readonly net: number;
  readonly points: number | null;
  readonly status: 'draft' | 'confirmed' | 'cancelRequest' | 'cancelled';
  readonly updatedBy: string;
}

const STATUS: Record<DemoInvoice['status'], { label: string; tone: Tone }> = {
  draft: { label: 'مسودة', tone: 'neu' },
  confirmed: { label: 'مؤكدة', tone: 'ok' },
  cancelRequest: { label: 'طلب إلغاء', tone: 'warn' },
  cancelled: { label: 'ملغاة', tone: 'bad' },
};

/** The five invoices of SalesInvoices.dc.html, repeated to 142 rows so paging shows. */
const SAMPLE: readonly Omit<DemoInvoice, 'id' | 'number'>[] = [
  { customer: 'مؤسسة النور للأدوات الصحية', customerSub: 'تاجر · طنطا', date: '2026-10-14T08:00:00Z', net: 42300, points: 420, status: 'cancelRequest', updatedBy: 'محمد سعيد · من ٥ س' },
  { customer: 'معرض الأمانة للسيراميك', customerSub: 'وكيل · شبين الكوم', date: '2026-10-11T08:00:00Z', net: 9600, points: 96, status: 'cancelRequest', updatedBy: 'ندى كمال · امبارح' },
  { customer: 'الحاج سيد عبد الرحمن', customerSub: 'تاجر · السادات', date: '2026-10-19T08:00:00Z', net: 28750, points: 288, status: 'draft', updatedBy: 'محمد سعيد · ١٠:١٢ ص' },
  { customer: 'شركة الدلتا للتوزيع', customerSub: 'موزّع · المنصورة', date: '2026-10-18T08:00:00Z', net: 121859, points: 1164, status: 'confirmed', updatedBy: 'هشام عادل · امبارح' },
  { customer: 'محلات أبو زيد للأدوات الصحية', customerSub: 'تاجر · المحلة', date: '2026-10-13T08:00:00Z', net: 6200, points: null, status: 'cancelled', updatedBy: 'هشام عادل · ١٣ أكتوبر' },
];

const INVOICES: readonly DemoInvoice[] = Array.from({ length: 142 }, (_, i) => ({
  ...SAMPLE[i % SAMPLE.length],
  id: 1042 - i,
  number: `INV-${String(1042 - i).padStart(4, '0')}`,
}));

/** A list in memory with the same shape as `createListQuery` (no API, no URL) for this page. */
function demoList(rows: readonly DemoInvoice[]) {
  const page = signal(1);
  const pageSize = signal(DEFAULT_PAGE_SIZE);
  const values = signal<Record<string, string>>({});
  const loading = signal(false);
  const error = signal<ApiError | null>(null);
  const matching = computed(() => {
    const { search = '', status = '' } = values();
    return rows.filter((row) => (!status || row.status === status) && (!search || row.number.includes(search) || row.customer.includes(search)));
  });
  const set = (change: () => void) => {
    change();
    return Promise.resolve(true);
  };
  const list: ListQuery<DemoInvoice> = {
    items: computed(() => (error() ? [] : matching().slice((page() - 1) * pageSize(), page() * pageSize()))),
    total: computed(() => (error() ? null : matching().length)),
    page,
    pageSize,
    loading,
    error,
    filters: values,
    filter: (key) => values()[key] ?? '',
    setFilter: (key, value) =>
      set(() => {
        values.update((current) => {
          const next = { ...current };
          if (value) {
            next[key] = value;
          } else {
            delete next[key];
          }
          return next;
        });
        page.set(1);
      }),
    setPage: (target) => set(() => page.set(target)),
    setPageSize: (size) =>
      set(() => {
        pageSize.set(size);
        page.set(1);
      }),
    reload: () => error.set(null),
  };
  return { list, loading, error };
}

const IMPORT_PREVIEW: ImportPreview = {
  fileName: 'عملاء-الغربية.xlsx',
  columns: [
    { key: 'name', header: 'الاسم', required: true },
    { key: 'phone', header: 'الموبايل', required: true },
    { key: 'type', header: 'النوع', required: true },
    { key: 'city', header: 'المدينة', required: false },
    { key: 'discount', header: 'الخصم الأول', required: false },
  ],
  rows: [
    ...Array.from({ length: 114 }, (_, i): ImportRow => ({
      row: i + 2 + (i >= 10 ? 1 : 0),
      values: { name: `عميل رقم ${i + 1}`, phone: `0100${String(1000000 + i)}`, type: 'تاجر', city: 'طنطا', discount: '٣' },
      errors: [],
    })),
    { row: 12, values: { name: 'محلات النجار', phone: '0101234', type: 'تاجر', city: 'طنطا', discount: '٣' }, errors: [{ column: 'phone', message: 'الرقم ناقص — لازم ١١ رقم' }] },
    { row: 27, values: { name: 'مؤسسة الفتح', phone: '01223344556', type: 'تاجر جملة', city: 'المحلة الكبرى', discount: '٥' }, errors: [{ column: 'type', message: 'اختار من القايمة: موزّع، وكيل، تاجر' }] },
    { row: 33, values: { name: null, phone: '01099887766', type: 'تاجر', city: 'زفتى', discount: null }, errors: [{ column: 'name', message: 'الاسم إجباري' }] },
    { row: 48, values: { name: 'محلات أبو زيد الجديدة', phone: '01011122233', type: 'تاجر', city: 'المحلة الكبرى', discount: '٤' }, errors: [{ column: 'phone', message: 'متسجل باسم «محلات أبو زيد للأدوات الصحية»' }] },
    { row: 61, values: { name: 'معرض الهدى', phone: '01155443322', type: 'وكيل', city: 'طنطه', discount: '٢' }, errors: [{ column: 'city', message: 'مش موجودة · تقصد «طنطا»؟' }] },
    { row: 90, values: { name: 'شركة السلام للتوزيع', phone: '01277665544', type: 'موزّع', city: 'كفر الزيات', discount: '١٥٠' }, errors: [{ column: 'discount', message: 'لازم بين ٠ و١٠٠' }] },
  ].sort((a, b) => a.row - b.row),
  validCount: 114,
  invalidCount: 6,
};

/**
 * Development-only page (FE-S4): the list table with its filters, paging and export, and the import
 * steps, on sample data from SalesInvoices.dc.html and ImportReview.dc.html. Compare it with those
 * screenshots in both themes and languages. The samples are data, so they are not translated.
 */
@Component({
  selector: 'sr-lists-page',
  imports: [
    Button,
    CellDef,
    Chip,
    ExportButton,
    FilterBar,
    FilterSelect,
    FilterDates,
    FilterToggle,
    ImportReview,
    ImportUpload,
    Search,
    Seg,
    SrNumberPipe,
    Stepper,
    Table,
    TableNote,
    Toasts,
  ],
  templateUrl: './lists-page.html',
  styleUrls: ['./components-page.scss', './lists-page.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListsPage {
  private readonly toasts = inject(ToastService);
  private readonly demo = demoList(INVOICES);

  protected readonly list = this.demo.list;
  protected readonly status = STATUS;
  protected readonly selection = signal<readonly RowKey[]>([]);
  protected readonly onlyMine = signal(false);

  protected readonly columns: readonly TableColumn<DemoInvoice>[] = [
    { key: 'number', header: 'الرقم', kind: 'code', width: '120px' },
    { key: 'customer', header: 'العميل' },
    { key: 'date', header: 'التاريخ', kind: 'date', dateStyle: 'short' },
    { key: 'net', header: 'الصافي', kind: 'money' },
    { key: 'points', header: 'النقاط', kind: 'number' },
    { key: 'status', header: 'الحالة' },
    { key: 'updatedBy', header: 'آخر تعديل' },
    { key: 'actions', header: 'إجراءات', hideHeader: true, exportable: false },
  ];
  protected readonly statuses: readonly FilterOption[] = Object.entries(STATUS).map(([value, { label }]) => ({ value, label }));

  protected readonly states: readonly SegOption<'data' | 'loading' | 'error' | 'empty'>[] = [
    { value: 'data', label: 'بيانات' },
    { value: 'loading', label: 'بيحمّل' },
    { value: 'error', label: 'غلط' },
    { value: 'empty', label: 'فاضي' },
  ];
  protected readonly state = signal<'data' | 'loading' | 'error' | 'empty' | null>('data');

  protected readonly step = signal(1);
  protected readonly reading = signal(false);
  protected readonly adding = signal(false);
  protected readonly preview = signal<ImportPreview | null>(null);

  protected showState(state: 'data' | 'loading' | 'error' | 'empty' | null): void {
    this.state.set(state);
    this.demo.loading.set(state === 'loading');
    this.demo.error.set(state === 'error' ? new ApiError(503, 'Common.ServiceUnavailable', 'الخدمة مش متاحة دلوقتي، جرّب كمان شوية.', '00-4bf92f35-00') : null);
    void this.list.setFilter('search', state === 'empty' ? 'لا يوجد' : null);
  }

  protected read(file: File): void {
    this.reading.set(true);
    setTimeout(() => {
      this.reading.set(false);
      this.preview.set({ ...IMPORT_PREVIEW, fileName: file.name });
      this.step.set(2);
    }, 600);
  }

  protected sample(): void {
    this.preview.set(IMPORT_PREVIEW);
    this.step.set(2);
  }

  protected add(): void {
    this.adding.set(true);
    setTimeout(() => {
      this.adding.set(false);
      this.step.set(3);
      this.toasts.success('اتضاف ١١٤ عميل');
    }, 800);
  }

  protected info(text: string): void {
    this.toasts.success(text);
  }
}
