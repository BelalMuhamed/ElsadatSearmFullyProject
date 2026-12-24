import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { PurchaseConfirmPage } from './purchase-confirm-page';
import { PurchaseConfirmPreview, PurchaseReceipt } from './purchase-invoices.models';
import { allowed, purchaseDraft } from './purchase-testing';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const names: Record<number, string> = { 1: 'مخزن السادات', 2: 'مخزن طنطا' };
const warehouses = [
  { id: 1, name: names[1], isDefault: true, isMine: false, status: 'Active' },
  { id: 2, name: names[2], isDefault: false, isMine: false, status: 'Active' },
  { id: 3, name: 'مخزن القاهرة', isDefault: false, isMine: false, status: 'Counting' },
  { id: 4, name: 'مخزن قديم', isDefault: false, isMine: false, status: 'Inactive' },
];

/** What the server would say about a split of the draft's 110 pieces. */
function previewOf(receipts: readonly PurchaseReceipt[], more: Partial<PurchaseConfirmPreview> = {}): PurchaseConfirmPreview {
  const isComplete = receipts.reduce((sum, receipt) => sum + receipt.quantity, 0) === 110;
  return {
    isComplete,
    warehouses: [...new Set(receipts.map(({ warehouseId }) => warehouseId))].map((warehouseId) => ({
      warehouseId,
      warehouseName: names[warehouseId],
      keepers: [`أمين ${warehouseId}`],
      blockedReason: null,
      products: receipts
        .filter((receipt) => receipt.warehouseId === warehouseId)
        .map(({ lineId, quantity }) => ({
          productId: lineId - 60,
          incoming: quantity,
          quantityBefore: 32,
          quantityAfter: 32 + quantity,
          avgCostBefore: 352,
          avgCostAfter: 358.1,
        })),
    })),
    entry: isComplete ? { lines: [{ accountName: 'المخزون', note: null, debit: 34100, credit: null }], totalDebit: 38874, totalCredit: 38874 } : null,
    duplicateOf: null,
    ...more,
  };
}

describe('PurchaseConfirmPage (screen 24)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'purchases/invoices/:id/confirm', component: PurchaseConfirmPage }, { path: '**', children: [] }], withComponentInputBinding()),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: () => true } },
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
  const button = (label: string) => [...root().querySelectorAll<HTMLElement>('button, a')].find((item) => text(item) === label);

  async function settle(wait = 0): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done, turn ? 0 : wait));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  const go = () => root().querySelector<HTMLButtonElement>('.go button')!;
  const reason = () => text(root().querySelector('.go .reason') ?? document.createElement('i'));
  const box = (label: string) => root().querySelector<HTMLInputElement>(`input[aria-label="${label}"]`)!;

  /** Answers the preview the page is waiting for, and gives back what it asked. */
  async function preview(more: Partial<PurchaseConfirmPreview> = {}, wait = 0): Promise<readonly PurchaseReceipt[]> {
    await settle(wait);
    const call = backend.expectOne('/api/purchase-invoices/40/confirm-preview');
    const receipts = call.request.body.receipts as PurchaseReceipt[];
    call.flush(ok(previewOf(receipts, more)));
    await settle();
    return receipts;
  }

  async function open(invoice = purchaseDraft(), first: Partial<PurchaseConfirmPreview> = {}): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/purchases/invoices/40/confirm');
    await settle();
    backend.expectOne('/api/purchase-invoices/40').flush(ok(invoice));
    backend.expectOne((request) => request.url === '/api/lookups/warehouses').flush(ok(warehouses));
    if (invoice.status === 'Draft') {
      expect(await preview(first)).toEqual([]);
    }
    await settle();
  }

  async function choose(index: number, more: Partial<PurchaseConfirmPreview> = {}): Promise<readonly PurchaseReceipt[]> {
    root().querySelectorAll<HTMLInputElement>('.card input')[index].click();
    return preview(more);
  }

  async function type(label: string, value: string): Promise<void> {
    box(label).value = value;
    box(label).dispatchEvent(new Event('input'));
    await settle();
  }

  it('starts with nothing chosen; a warehouse under a count is locked, an inactive one is not there', async () => {
    await open();
    const cards = [...root().querySelectorAll('.card')];
    expect(cards.map(text)).toEqual(['مخزن السادات', 'مخزن طنطا', 'مخزن القاهرة عليه جرد دلوقتي']);
    expect(cards.map((card) => card.querySelector('input')!.disabled)).toEqual([false, false, true]);
    expect(root().querySelectorAll('.card input:checked').length).toBe(0);
    expect(reason()).toBe('اختار المخزن الأول.');
  });

  it('a click puts the whole invoice in a warehouse, and confirming sends it with the row version', async () => {
    await open();
    expect(await choose(0)).toEqual([
      { lineId: 71, warehouseId: 1, quantity: 100 },
      { lineId: 72, warehouseId: 1, quantity: 10 },
    ]);
    expect(text(root().querySelector('tbody')!)).toContain('٣٢ ← ١٣٢');
    expect(text(root())).toContain('هيوصل إشعار بإذن الاستلام لـ أمين 1');
    expect(text(go())).toBe('أكّد الاستلام في مخزن السادات');
    expect(reason()).toBe('');
    go().click();
    await settle();
    const call = backend.expectOne('/api/purchase-invoices/40/confirm');
    expect(call.request.body.rowVersion).toBe('AAAA');
    expect(call.request.body.receipts.length).toBe(2);
    call.flush(ok({ id: 40, number: 'PUR-0012', journalEntryNumber: 'JE-0040' }));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/purchases/invoices/40');
  });

  it('splits over two warehouses, locked while something is left (D169)', async () => {
    await open();
    await choose(0);
    button('وزّع على أكتر من مخزن')!.click();
    await settle();
    expect(box('كمية منتج 11 في مخزن السادات').value).toBe('100');
    expect(box('كمية منتج 11 في مخزن القاهرة').disabled).toBe(true);

    await type('كمية منتج 11 في مخزن السادات', '60');
    expect(text(root().querySelector('.left')!)).toBe('فاضل ٤٠');
    expect(reason()).toBe('لسه فيه كميات من غير مخزن.');
    await preview({}, 350);

    await type('كمية منتج 11 في مخزن طنطا', '٤٠');
    expect(await preview({}, 350)).toContainEqual({ lineId: 71, warehouseId: 2, quantity: 40 });
    expect(text(root().querySelector('.left')!)).toBe('اتوزّع كله');
    expect(text(go())).toBe('أكّد الاستلام في مخزنين');
    expect(reason()).toBe('');
  });

  it('never asks the server about a wrong or too big quantity', async () => {
    await open();
    await choose(0);
    button('وزّع على أكتر من مخزن')!.click();
    await settle();
    await type('كمية منتج 11 في مخزن طنطا', '5');
    await settle(350);
    expect(text(root().querySelector('.left')!)).toBe('زيادة ٥');
    expect(reason()).toBe('فيه منتج موزّع منه أكتر من كميته في الفاتورة.');
    await type('كمية منتج 11 في مخزن طنطا', 'خمسة');
    await settle(350);
    expect(reason()).toBe('فيه كمية مكتوبة غلط.');
  });

  it('going back to one warehouse puts everything in it again', async () => {
    await open();
    await choose(0);
    button('وزّع على أكتر من مخزن')!.click();
    await settle();
    await type('كمية منتج 11 في مخزن السادات', '60');
    await preview({}, 350);
    button('رجوع لمخزن واحد')!.click();
    expect(await preview()).toEqual([
      { lineId: 71, warehouseId: 1, quantity: 100 },
      { lineId: 72, warehouseId: 1, quantity: 10 },
    ]);
    expect(reason()).toBe('');
  });

  it('warns about the supplier number used before (D168) without blocking', async () => {
    const duplicateOf = { id: 9, number: 'PUR-0009', date: '2026-12-01', status: 'Confirmed' } as const;
    await open(purchaseDraft(), { duplicateOf });
    expect(text(root())).toContain('PUR-0009');
    await choose(0, { duplicateOf });
    expect(reason()).toBe('');
  });

  it('says why the invoice can not be confirmed', async () => {
    await open(purchaseDraft({ actions: { ...allowed, canConfirm: false, confirmBlockedReason: 'المورد موقوف' } }));
    expect(reason()).toBe('المورد موقوف');
  });

  it('shows a refusal, and asks again what it would do', async () => {
    await open();
    await choose(0);
    go().click();
    await settle();
    backend.expectOne('/api/purchase-invoices/40/confirm').flush(...refusal(409, 'Warehouse.Counting', 'المخزن عليه جرد'));
    await preview();
    expect(text(root().querySelector('[role=alert]')!)).toBe('المخزن عليه جرد');
  });

  it('reads the draft again when someone changed it meanwhile', async () => {
    await open();
    await choose(0);
    go().click();
    await settle();
    backend.expectOne('/api/purchase-invoices/40/confirm').flush(...refusal(409, 'Common.ConcurrencyConflict', 'اتغيّرت'));
    await settle();
    backend.expectOne('/api/purchase-invoices/40').flush(ok(purchaseDraft({ rowVersion: 'BBBB' })));
    expect(await preview()).toEqual([]);
    expect(root().querySelectorAll('.card input:checked').length).toBe(0);
    expect(reason()).toBe('اختار المخزن الأول.');
  });

  it('has nothing to confirm on an invoice that is no longer a draft', async () => {
    await open(purchaseDraft({ status: 'Confirmed', number: 'PUR-0012' }));
    expect(text(root())).toContain('مبقتش مسودة');
    expect(root().querySelector('.go')).toBeNull();
  });
});
