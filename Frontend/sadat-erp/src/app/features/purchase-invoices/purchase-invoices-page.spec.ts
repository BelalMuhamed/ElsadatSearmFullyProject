import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { PurchaseInvoiceRow } from './purchase-invoices.models';
import { PurchaseInvoicesPage } from './purchase-invoices-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const row = (id: number, more: Partial<PurchaseInvoiceRow> = {}): PurchaseInvoiceRow => ({
  id,
  number: `PUR-000${id}`,
  supplierId: 3,
  supplierName: 'مصنع الشرق',
  supplierInvoiceNumber: '7712',
  date: '2026-12-20',
  totalAmount: 43280.33,
  warehouses: ['مخزن السادات', 'مخزن طنطا', 'مخزن المحلة'],
  status: 'Confirmed',
  cancelPending: false,
  lastChangeBy: 'منى',
  lastChangeAt: '2026-12-20T08:00:00Z',
  ...more,
});
const draft = row(1, { number: null, status: 'Draft', warehouses: [], supplierInvoiceNumber: null });
const answer = {
  invoices: { items: [draft, row(2), row(3, { cancelPending: true })], page: 1, pageSize: 25, totalCount: 3, totalPages: 1 },
  summary: { draft: { count: 1, total: 500 }, confirmed: { count: 9, total: 43280 }, cancelPending: { count: 1 }, cancelled: { count: 0 } },
};

describe('PurchaseInvoicesPage (screen 22)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['View', 'Create', 'Update', 'Delete', 'Export', 'Confirm'].forEach((action) => held.add(`Purchases.Invoices.${action}`));
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'purchases/invoices', component: PurchaseInvoicesPage }, { path: '**', children: [] }], withComponentInputBinding()),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code) } },
        { provide: ConfirmService, useValue: confirm },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  const root = () => harness.routeNativeElement!.parentElement!;
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();
  const rows = () => [...root().querySelectorAll('tbody tr')];
  const tiles = () => [...root().querySelectorAll<HTMLButtonElement>('sr-kpi button')];

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function answerList(data: unknown = answer): Promise<URLSearchParams> {
    const call = backend.expectOne((request) => request.url === '/api/purchase-invoices');
    call.flush(ok(data));
    await settle();
    return new URLSearchParams(call.request.params.toString());
  }

  async function open(url = '/purchases/invoices', data: unknown = answer): Promise<URLSearchParams> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne((request) => request.url === '/api/lookups/warehouses').flush(ok([{ id: 1, name: 'مخزن السادات' }]));
    return answerList(data);
  }

  it('shows a draft without a number, and the warehouses of a confirmed one', async () => {
    await open();
    expect(text(rows()[0])).toContain('مسودة');
    expect(text(rows()[1])).toContain('PUR-0002');
    expect(text(rows()[1])).toContain('مخزن السادات +٢');
    expect(text(rows()[1])).toContain('مؤكدة');
    expect(text(rows()[2])).toContain('طلب إلغاء');
  });

  it('confirms, edits and deletes drafts only; every row opens its details', async () => {
    await open();
    expect(rows()[0].querySelector('a[href="/purchases/invoices/1/confirm"]')).not.toBeNull();
    expect(rows()[0].querySelector('sr-menu-button')).not.toBeNull();
    expect(rows()[1].querySelector('sr-menu-button, a[href$="confirm"]')).toBeNull();
    expect(rows().map((item) => item.querySelector('a.number')!.getAttribute('href'))).toEqual([1, 2, 3].map((id) => `/purchases/invoices/${id}`));
  });

  it('who may not confirm edits a draft from its button', async () => {
    held.delete('Purchases.Invoices.Confirm');
    await open();
    expect(rows()[0].querySelector('a[href="/purchases/invoices/1/edit"]')).not.toBeNull();
    expect(rows()[0].querySelector('a[href$="confirm"]')).toBeNull();
  });

  it('gives a viewer the details without any amount (D174)', async () => {
    held.clear();
    held.add('Purchases.Invoices.View');
    await open('/purchases/invoices', {
      invoices: { ...answer.invoices, items: answer.invoices.items.map((item) => ({ ...item, totalAmount: null })) },
      summary: { ...answer.summary, draft: { count: 1, total: null }, confirmed: { count: 9, total: null } },
    });
    expect(root().querySelector('a[href="/purchases/invoices/new"], sr-export-button, sr-menu-button, a[href$="edit"], a[href$="confirm"]')).toBeNull();
    expect(text(rows()[0])).toContain('التفاصيل');
    expect([...root().querySelectorAll('thead th')].map(text)).not.toContain('الصافي');
    expect(root().querySelector('sr-kpi small')).toBeNull();
  });

  it('a tile turns the status filter on, and off again', async () => {
    await open();
    expect(tiles().map((tile) => text(tile.querySelector('b')!))).toEqual(['١', '٩', '١', '٠']);
    tiles()[0].click();
    await settle();
    expect((await answerList()).get('status')).toBe('Draft');
    expect(TestBed.inject(Router).url).toContain('status=Draft');
    expect(tiles()[0].getAttribute('aria-pressed')).toBe('true');
    tiles()[0].click();
    await settle();
    expect((await answerList()).get('status')).toBeNull();
  });

  it('reads the filters from the URL, the supplier by name', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/purchases/invoices?supplierId=3&from=2026-12-01');
    await settle();
    backend.expectOne((request) => request.url === '/api/lookups/warehouses').flush(ok([]));
    const supplier = backend.expectOne((request) => request.url === '/api/lookups/suppliers');
    expect(supplier.request.params.get('includeId')).toBe('3');
    supplier.flush(ok([{ id: 3, name: 'مصنع الشرق', phone: '1', balance: null }]));
    const params = await answerList();
    expect(params.get('supplierId')).toBe('3');
    expect(params.get('from')).toBe('2026-12-01');
    expect(root().querySelector<HTMLInputElement>('sr-combobox input')!.value).toBe('مصنع الشرق');
  });

  it('deletes a draft after asking, then reads the list again', async () => {
    await open();
    confirm.ask.mockResolvedValue(true);
    rows()[0].querySelector<HTMLButtonElement>('sr-menu-button button')!.click();
    await settle();
    document.querySelector<HTMLElement>('[role=menuitem].danger')!.click();
    await settle();
    const call = backend.expectOne('/api/purchase-invoices/1');
    expect(call.request.method).toBe('DELETE');
    call.flush(ok(null));
    await settle();
    await answerList();
  });
});
