import { HttpHeaders, HttpResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { fileNameOf } from '../../core/api/api-client';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { ModalService, ToastService } from '../ui';
import { TableColumn } from '../ui/table/table.models';
import { ExportDialog, ExportRequest, cairoStamp } from './export-dialog';

const columns: readonly TableColumn<never>[] = [
  { key: 'number', header: 'الرقم', kind: 'code' },
  { key: 'customer', header: 'العميل' },
  { key: 'net', header: 'الصافي', kind: 'money' },
  { key: 'actions', header: 'إجراءات', exportable: false },
];

const request = (overrides: Partial<ExportRequest> = {}): ExportRequest => ({
  title: 'فواتير البيع',
  path: 'sales/invoices/export',
  fileNamePrefix: 'sales-invoices',
  columns,
  filters: { status: 'confirmed' },
  page: 2,
  pageSize: 25,
  pageCount: 25,
  total: 142,
  selection: [],
  ...overrides,
});

describe('Export (screen 65, D59)', () => {
  let saveClick: ReturnType<typeof vi.fn<() => void>>;

  beforeEach(() => {
    localStorage.clear();
    // jsdom can't download: catch the save link's click and fake the blob URL.
    saveClick = vi.fn<() => void>();
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(saveClick);
    URL.createObjectURL = vi.fn(() => 'blob:x');
    URL.revokeObjectURL = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        { provide: LOCALE_ID, useValue: 'ar' },
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
      ],
    });
  });

  afterEach(() => {
    vi.restoreAllMocks();
    document.querySelectorAll('.cdk-overlay-container').forEach((node) => (node.innerHTML = ''));
  });

  async function open(data: ExportRequest) {
    const ref = TestBed.inject(ModalService).open<boolean, ExportRequest>(ExportDialog, { data });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    const dialog = document.querySelector<HTMLElement>('sr-export-dialog')!;
    const closed = vi.fn();
    ref.closed.subscribe(closed);
    const stable = async () => {
      TestBed.tick();
      await new Promise((resolve) => setTimeout(resolve));
    };
    const primary = () => dialog.querySelector<HTMLButtonElement>('sr-dialog-footer button')!;
    return { dialog, closed, stable, primary, http: TestBed.inject(HttpTestingController) };
  }

  it('starts on all results with these filters, every exportable column ticked', async () => {
    const { dialog, primary } = await open(request());
    expect(dialog.querySelector('h2')!.textContent).toBe('تصدير فواتير البيع');
    const labels = Array.from(dialog.querySelectorAll('.columns label')).map((l) => l.textContent!.trim());
    expect(labels).toEqual(['الرقم', 'العميل', 'الصافي']);
    expect(dialog.querySelector<HTMLInputElement>('input[value=all]')!.checked).toBe(true);
    expect(dialog.querySelector<HTMLInputElement>('input[value=selected]')!.disabled).toBe(true);
    expect(primary().textContent!.trim()).toBe('صدّر Excel (١٤٢)');
    expect(dialog.querySelector('.file bdi')!.textContent).toMatch(/^sales-invoices-\d{8}-\d{4}\.xlsx$/);
  });

  it('a whole list (the accounts tree): no scope choice, no page or ids sent', async () => {
    const { dialog, primary, http } = await open(request({ whole: true, filters: {}, total: 40, pageCount: 40 }));
    expect(dialog.querySelector('input[type=radio]')).toBeNull();
    expect(primary().textContent!.trim()).toBe('صدّر Excel (٤٠)');
    primary().click();
    const sent = http.expectOne((r) => r.url === '/api/sales/invoices/export');
    expect(sent.request.params.has('page')).toBe(false);
    expect(sent.request.params.has('ids')).toBe(false);
    sent.flush(new Blob(['x']));
  });

  it('sends the filters, the format, the ticked columns in table order and the scope', async () => {
    const { dialog, stable, primary, http } = await open(request({ selection: [1038, 1040] }));
    expect(dialog.querySelector<HTMLInputElement>('input[value=selected]')!.checked).toBe(true);

    dialog.querySelectorAll<HTMLInputElement>('.columns input')[1].click(); // untick «العميل»
    dialog.querySelectorAll<HTMLButtonElement>('sr-seg button')[1].click(); // PDF
    await stable();
    expect(primary().textContent!.trim()).toBe('صدّر PDF (٢)');

    primary().click();
    const sent = http.expectOne((r) => r.url === '/api/sales/invoices/export');
    const params = sent.request.params;
    expect(params.get('status')).toBe('confirmed');
    expect(params.get('format')).toBe('pdf');
    expect(params.get('columns')).toBe('number,net');
    expect(params.get('ids')).toBe('1038,1040');
    expect(params.has('page')).toBe(false);
    expect(sent.request.responseType).toBe('blob');
    sent.flush(new Blob(['x']));
  });

  it('an extra choice of the list (the journal layout) is shown and sent', async () => {
    const choice = { key: 'layout', label: 'كل سطر في الملف', options: [{ value: 'Entries', label: 'قيد' }, { value: 'Lines', label: 'سطر قيد' }], value: 'Entries' };
    const { dialog, stable, primary, http } = await open(request({ choice }));
    const segs = dialog.querySelectorAll('sr-seg');
    expect(segs.length).toBe(2);
    segs[1].querySelectorAll<HTMLButtonElement>('button')[1].click();
    await stable();
    primary().click();
    const sent = http.expectOne((r) => r.url === '/api/sales/invoices/export');
    expect(sent.request.params.get('layout')).toBe('Lines');
    sent.flush(new Blob(['x']));
  });

  it('current page sends page and pageSize', async () => {
    const { dialog, stable, primary, http } = await open(request());
    dialog.querySelector<HTMLInputElement>('input[value=page]')!.click();
    await stable();
    primary().click();
    const params = http.expectOne(() => true).request.params;
    expect(params.get('page')).toBe('2');
    expect(params.get('pageSize')).toBe('25');
    expect(params.has('ids')).toBe(false);
  });

  it('more than 5000 rows: the button stays off and says why (D45, rule 5)', async () => {
    const { dialog, primary, http } = await open(request({ total: 6200 }));
    expect(primary().getAttribute('aria-disabled')).toBe('true');
    const reason = dialog.querySelector(`#${primary().getAttribute('aria-describedby')}`)!;
    expect(reason.textContent!.trim()).toBe('أكتر من ٥٬٠٠٠ صف. ضيّق الفلاتر وجرّب تاني.');
    primary().click();
    http.expectNone(() => true);
  });

  it('no column ticked: off with its reason', async () => {
    const { dialog, stable, primary } = await open(request());
    dialog.querySelectorAll<HTMLInputElement>('.columns input').forEach((box) => box.click());
    await stable();
    const reason = dialog.querySelector(`#${primary().getAttribute('aria-describedby')}`)!;
    expect(reason.textContent!.trim()).toBe('اختار عمود واحد على الأقل.');
  });

  it('success: saves the file under the server name, toasts and closes', async () => {
    const toast = vi.spyOn(TestBed.inject(ToastService), 'success');
    const { closed, stable, primary, http } = await open(request());

    primary().click();
    http.expectOne(() => true).flush(new Blob(['x']), {
      headers: { 'Content-Disposition': "attachment; filename=x.xlsx; filename*=UTF-8''sales-invoices-20261019-1412.xlsx" },
    });
    await stable();
    expect(saveClick).toHaveBeenCalledTimes(1);
    expect(toast).toHaveBeenCalledWith('الملف نزل: sales-invoices-20261019-1412.xlsx');
    expect(closed).toHaveBeenCalledWith(true);
  });

  it('failure: the server message stays in the dialog', async () => {
    const { dialog, closed, stable, primary, http } = await open(request());
    primary().click();
    const body = JSON.stringify({ isSuccess: false, code: 'Export.TooManyRows', message: 'الصفوف أكتر من ٥٠٠٠' });
    http.expectOne(() => true).flush(new Blob([body]), { status: 400, statusText: 'Bad Request' });
    await stable();
    await stable();
    expect(dialog.querySelector('sr-note')!.textContent!.trim()).toBe('الصفوف أكتر من ٥٠٠٠');
    expect(closed).not.toHaveBeenCalled();
  });
});

describe('file names', () => {
  const response = (value: string) => new HttpResponse({ headers: new HttpHeaders({ 'Content-Disposition': value }) });

  it('reads the encoded name first, then the plain one', () => {
    expect(fileNameOf(response("attachment; filename=a.xlsx; filename*=UTF-8''%D9%81%D9%88%D8%A7%D8%AA%D9%8A%D8%B1.xlsx"))).toBe('فواتير.xlsx');
    expect(fileNameOf(response('attachment; filename="INV-1041-A4.pdf"'))).toBe('INV-1041-A4.pdf');
    expect(fileNameOf(new HttpResponse())).toBe('download');
  });

  it('the preview stamp is Cairo time like the server', () => {
    expect(cairoStamp(new Date('2026-10-19T12:12:00Z'))).toBe('20261019-1512');
  });
});
