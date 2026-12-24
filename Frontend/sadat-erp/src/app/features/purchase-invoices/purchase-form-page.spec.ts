import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { ModalService } from '../../shared/ui/dialog/dialog.service';
import { PurchaseFormPage } from './purchase-form-page';
import { purchaseDraft, purchaseLine } from './purchase-testing';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string, errors: Record<string, string[]> | null = null) =>
  [{ isSuccess: false, statusCode, code, message, errors }, { status: statusCode, statusText: 'x' }] as const;

const suppliers = [{ id: 3, name: 'مصنع الشرق', phone: '0223456789', balance: 214800 }];
const products = [
  { id: 11, code: 'MX-1', name: 'خلاط حوض' },
  { id: 12, code: 'MX-2', name: 'خلاط دش' },
];
const draft = purchaseDraft({
  supplierInvoiceNumber: null,
  lines: [purchaseLine(1, 11, 10, { productCode: 'MX-1', productName: 'خلاط حوض', discountType: 'Percent', discountValue: 5 })],
});

describe('PurchaseFormPage (screen 23)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const confirm = { ask: vi.fn() };
  const modal = { open: vi.fn() };

  beforeAll(() => (Element.prototype.scrollIntoView ??= () => undefined));

  beforeEach(() => {
    confirm.ask.mockReset();
    modal.open.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'purchases/invoices/new', component: PurchaseFormPage },
            { path: 'purchases/invoices/:id/edit', component: PurchaseFormPage },
            { path: '**', children: [] },
          ],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: () => true } },
        { provide: ConfirmService, useValue: confirm },
        { provide: ModalService, useValue: modal },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  const root = () => harness.routeNativeElement!;
  const page = () => harness.routeDebugElement!.componentInstance as PurchaseFormPage;
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();
  const button = (label: string) => [...root().querySelectorAll<HTMLButtonElement>('button')].find((item) => text(item) === label)!;
  const rows = () => [...root().querySelectorAll('.row:not(.header)')];
  const cell = (row: number, column: number) => rows()[row].querySelectorAll<HTMLInputElement>('input')[column];
  const box = (label: string) =>
    [...root().querySelectorAll('sr-field')].find((field) => text(field.querySelector('label')!).startsWith(label))!.querySelector('input')!;
  const net = () => text(root().querySelector('.net dd')!);

  async function settle(wait = 0): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done, turn ? 0 : wait));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(url: string): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
  }

  async function openNew(): Promise<void> {
    await open('/purchases/invoices/new');
    backend.expectOne('/api/lookups/vat-rate').flush(ok({ vatRate: 14 }));
    await settle();
  }

  async function openDraft(invoice = draft, lastPrice = 300): Promise<void> {
    await open('/purchases/invoices/40/edit');
    backend.expectOne('/api/purchase-invoices/40').flush(ok(invoice));
    await settle();
    if (invoice.status === 'Draft') {
      backend.expectOne((request) => request.url === '/api/lookups/suppliers').flush(ok(suppliers));
      backend
        .expectOne((request) => request.url === '/api/purchase-invoices/last-prices')
        .flush(ok([{ productId: 11, unitPrice: lastPrice, date: '2026-11-01' }]));
      await settle();
    }
  }

  function type(input: HTMLInputElement, value: string): void {
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  /** Opens a picker and takes the option with this name. */
  async function pick(input: HTMLInputElement, url: string, answer: unknown, name: string): Promise<void> {
    input.dispatchEvent(new Event('focus'));
    await settle();
    backend.expectOne((request) => request.url === url).flush(ok(answer));
    await settle();
    [...document.querySelectorAll<HTMLElement>('[role=option]')].find((option) => option.textContent!.includes(name))!.click();
    await settle();
  }

  const suppliersOpened = () => backend.expectOne((request) => request.url === '/api/lookups/suppliers').flush(ok(suppliers));

  async function addProduct(name: string, prices: unknown[] | null = []): Promise<void> {
    await pick(root().querySelector<HTMLInputElement>('.add input')!, '/api/lookups/products', products, name);
    if (prices) {
      backend.expectOne((request) => request.url === '/api/purchase-invoices/last-prices').flush(ok(prices));
      await settle();
    }
  }

  it('starts with the company VAT rate and nothing to lose', async () => {
    await openNew();
    expect(box('ضريبة المشتريات').value).toBe('14');
    expect(page().hasUnsavedChanges()).toBe(false);
  });

  it('writes a new draft: totals live, and the server gets what was typed', async () => {
    await openNew();
    await pick(box('المورد'), '/api/lookups/suppliers', suppliers, 'مصنع الشرق');
    backend.expectOne((request) => request.url === '/api/lookups/suppliers' && request.params.get('includeId') === '3').flush(ok(suppliers));
    await settle();
    expect(text(root().querySelector('.supplier .hint')!)).toContain('علينا ٢١٤٬٨٠٠');

    await addProduct('خلاط حوض');
    expect(document.activeElement).toBe(cell(0, 0));
    type(cell(0, 0), '٢');
    type(cell(0, 1), '100');
    type(cell(0, 2), '10');
    await settle();
    expect(net()).toContain('٢٠٥٫٢'); // 200 - 10% = 180, + 14%
    expect(page().hasUnsavedChanges()).toBe(true);

    button('احفظ كمسودة').click();
    await settle();
    const call = backend.expectOne('/api/purchase-invoices');
    expect(call.request.body).toEqual({
      supplierId: 3,
      supplierInvoiceNumber: null,
      supplierInvoiceDate: null,
      discountType: null,
      discountValue: null,
      vatRate: 14,
      note: null,
      lines: [{ productId: 11, quantity: 2, unitPrice: 100, discountType: 'Percent', discountValue: 10 }],
    });
    call.flush(ok({ id: 41 }));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/purchases/invoices');
  });

  it('«احفظ وأكّد» saves the draft, then opens the page of the warehouses', async () => {
    await openDraft();
    type(cell(0, 0), '12');
    await settle();
    button('احفظ وأكّد').click();
    await settle();
    const call = backend.expectOne('/api/purchase-invoices/40');
    expect(call.request.method).toBe('PUT');
    call.flush(ok({ id: 40 }));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/purchases/invoices/40/confirm');
  });

  it('«احفظ وأكّد» on an unchanged draft saves nothing', async () => {
    await openDraft();
    button('احفظ وأكّد').click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/purchases/invoices/40/confirm');
  });

  it('says what is missing instead of saving', async () => {
    await openNew();
    button('احفظ كمسودة').click();
    await settle();
    suppliersOpened(); // the first wrong box gets the focus
    expect(text(root())).toContain('اختار المورد.');
    expect(text(root())).toContain('ضيف منتج واحد على الأقل.');
    await addProduct('خلاط حوض');
    button('احفظ كمسودة').click();
    await settle();
    suppliersOpened();
    expect(text(root().querySelector('.row-error')!)).toContain('اكتب سعر الشراء');
  });

  it('warns about a higher price without blocking', async () => {
    await openDraft();
    expect(text(root().querySelector('.last.dearer')!)).toContain('▲');
    expect(text(root().querySelector('.side')!)).toContain('سعر واحد أعلى من آخر مرة');
    type(cell(0, 1), '300');
    await settle();
    expect(root().querySelector('.dearer')).toBeNull();
  });

  it('allows the same product on two lines, with a warning (D170)', async () => {
    await openDraft();
    await addProduct('خلاط حوض', null); // its price is known already
    expect(rows().length).toBe(2);
    expect(text(root().querySelector('.side')!)).toContain('مكرر في أكتر من سطر: خلاط حوض');
  });

  it('warns when the supplier number was used before, asking about other invoices only (D168)', async () => {
    await openDraft();
    type(box('رقم فاتورة المورد'), '7712');
    await settle(450);
    const call = backend.expectOne((request) => request.url === '/api/purchase-invoices/supplier-number');
    expect(call.request.params.get('number')).toBe('7712');
    expect(call.request.params.get('exceptId')).toBe('40');
    call.flush(ok({ id: 9, number: 'PUR-0009', date: '2026-12-01', status: 'Confirmed' }));
    await settle();
    expect(text(root().querySelector('.number-note')!)).toContain('PUR-0009');
  });

  it('refuses a line discount above the line', async () => {
    await openDraft();
    const type$ = rows()[0].querySelector<HTMLSelectElement>('select')!;
    type$.value = 'Amount';
    type$.dispatchEvent(new Event('input'));
    type$.dispatchEvent(new Event('change'));
    type(cell(0, 2), '3100.01');
    button('احفظ كمسودة').click();
    await settle();
    expect(text(root().querySelector('.row-error')!)).toBe('الخصم أكبر من المبلغ نفسه.');
  });

  it('sends the row version, and puts a line error from the server under its line', async () => {
    await openDraft();
    type(cell(0, 0), '12');
    button('احفظ كمسودة').click();
    await settle();
    const call = backend.expectOne('/api/purchase-invoices/40');
    expect(call.request.method).toBe('PUT');
    expect(call.request.body.rowVersion).toBe('AAAA');
    call.flush(...refusal(400, 'Common.ValidationFailed', 'راجع البيانات', { 'lines[0].unitPrice': ['سعر غلط'] }));
    await settle();
    expect(text(root().querySelector('.row-error')!)).toBe('سعر غلط');
    expect(page().hasUnsavedChanges()).toBe(true);
  });

  it('offers the new version when someone else changed the draft', async () => {
    await openDraft();
    confirm.ask.mockResolvedValue(true);
    type(cell(0, 0), '12');
    button('احفظ كمسودة').click();
    await settle();
    backend.expectOne('/api/purchase-invoices/40').flush(...refusal(409, 'Common.ConcurrencyConflict', 'اتغيرت'));
    await settle();
    backend.expectOne('/api/purchase-invoices/40').flush(ok({ ...draft, rowVersion: 'BBBB', lines: [{ ...draft.lines[0], quantity: 7 }] }));
    await settle();
    expect(cell(0, 0).value).toBe('7');
    expect(page().hasUnsavedChanges()).toBe(false);
  });

  it('does not open a confirmed invoice for editing', async () => {
    await openDraft({ ...draft, status: 'Confirmed', number: 'PUR-0040' });
    expect(root().querySelector('form')).toBeNull();
    expect(text(root())).toContain('مبقتش مسودة');
  });

  it('adds the lines of the Excel file to the ones there', async () => {
    await openDraft();
    modal.open.mockReturnValue({
      closed: of([{ productId: 12, productCode: 'MX-2', productName: 'خلاط دش', quantity: 4, unitPrice: 50, discountPercent: null }]),
    });
    button('استيراد سطور من Excel').click();
    await settle();
    backend.expectOne((request) => request.url === '/api/purchase-invoices/last-prices').flush(ok([]));
    await settle();
    expect(modal.open.mock.calls[0][1]).toEqual({ data: { room: 499 }, wide: true });
    expect(rows().length).toBe(2);
    expect(cell(1, 1).value).toBe('50');
  });
});
