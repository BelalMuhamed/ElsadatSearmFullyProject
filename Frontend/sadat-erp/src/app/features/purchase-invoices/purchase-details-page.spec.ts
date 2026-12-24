import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { PurchaseDetailsPage } from './purchase-details-page';
import { PurchaseInvoiceDetails } from './purchase-invoices.models';
import { allowed, purchaseDraft, purchaseLine } from './purchase-testing';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const confirmed = purchaseDraft({
  number: 'PUR-0012',
  status: 'Confirmed',
  lines: [
    purchaseLine(71, 11, 100, {
      receipts: [
        { warehouseId: 1, warehouseName: 'مخزن السادات', quantity: 60 },
        { warehouseId: 2, warehouseName: 'مخزن طنطا', quantity: 40 },
      ],
    }),
    purchaseLine(72, 12, 10, { receipts: [{ warehouseId: 1, warehouseName: 'مخزن السادات', quantity: 10 }] }),
  ],
  entries: [{ number: 'JE-0040', date: '2026-12-11', description: 'فاتورة شراء PUR-0012', link: { kind: 'JournalEntry', id: '90' } }],
  actions: { ...allowed, canEdit: false, canConfirm: false, canCancel: true, cancelBlockedReason: null, canRequestCancel: true, requestCancelBlockedReason: null },
});

describe('PurchaseDetailsPage', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn(), askReason: vi.fn() };

  beforeEach(() => {
    held.clear();
    confirm.askReason.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'purchases/invoices/:id', component: PurchaseDetailsPage }, { path: '**', children: [] }], withComponentInputBinding()),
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
  const button = (label: string) => [...root().querySelectorAll<HTMLElement>('button, a')].find((item) => text(item) === label);

  async function settle(wait = 0): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done, turn ? 0 : wait));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  const answer = (invoice: PurchaseInvoiceDetails) => backend.expectOne('/api/purchase-invoices/40').flush(ok(invoice));

  async function open(invoice: PurchaseInvoiceDetails, ...actions: string[]): Promise<void> {
    ['View', ...actions].forEach((action) => held.add(`Purchases.Invoices.${action}`));
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/purchases/invoices/40');
    await settle();
    answer(invoice);
    await settle();
  }

  it('shows a viewer the products of a draft without any amount (D174)', async () => {
    const hidden = { unitPrice: null, discountAmount: null, lineTotal: null };
    await open(
      purchaseDraft({
        lines: [purchaseLine(71, 11, 100, hidden)],
        linesTotal: null,
        discountAmount: null,
        vatAmount: null,
        totalAmount: null,
      }),
    );
    expect(text(root())).toContain('منتج 11');
    expect([...root().querySelectorAll('thead th')].map(text)).toEqual(['الكود', 'المنتج', 'الكمية']);
    expect(text(root())).not.toContain('الحساب');
    expect(root().querySelector('sr-page-header button, sr-page-header .actions a')).toBeNull();
  });

  it('gives the prices permission the amounts and the printing', async () => {
    await open(purchaseDraft(), 'ViewPrices');
    expect(text(root().querySelector('.net dd')!)).toContain('٣٨٬٨٧٤');
    expect(root().querySelectorAll('thead th').length).toBe(6);
    expect(button('اطبع الفاتورة')).toBeDefined();
  });

  it('a draft goes to the confirm page, or says why not', async () => {
    await open(purchaseDraft({ actions: { ...allowed, canConfirm: false, confirmBlockedReason: 'المورد موقوف' } }), 'Confirm');
    const go = button('أكّد واستلم')!;
    expect(go.getAttribute('href')).toBe('/purchases/invoices/40/confirm');
    expect(go.getAttribute('aria-disabled')).toBe('true');
    expect(text(root())).toContain('المورد موقوف');
  });

  it('shows where a confirmed one went, with the slips and its entry', async () => {
    held.add('Accounting.JournalEntries.View');
    await open(confirmed);
    expect(text(root())).toContain('مخزن السادات٧٠ قطعة');
    expect(text(root())).toContain('مخزن طنطا٤٠ قطعة');
    expect(root().querySelector('a[href="/purchases/invoices/40/receipts/2"]')).not.toBeNull();
    expect(root().querySelector('a[href="/accounts/journal/90"]')).not.toBeNull();
    expect(button('اطلب إلغاء')).toBeUndefined();
  });

  it('an approver cancels at once with a reason', async () => {
    confirm.askReason.mockResolvedValue('اتكررت');
    await open(confirmed, 'Approve', 'Update');
    button('إلغاء الفاتورة')!.click();
    await settle();
    expect(confirm.askReason.mock.calls[0][0].consequences[0]).toContain('مخزن السادات');
    const call = backend.expectOne('/api/purchase-invoices/40/cancel');
    expect(call.request.body).toEqual({ reason: 'اتكررت' });
    call.flush(ok({ reversalNumber: 'JE-0041' }));
    await settle();
    answer({ ...confirmed, status: 'Cancelled', cancelReason: 'اتكررت' });
    await settle();
    expect(text(root())).toContain('الفاتورة اتلغت: «اتكررت»');
    expect(button('إلغاء الفاتورة')).toBeUndefined();
  });

  it('whoever may only edit sends a request, and sees it waiting', async () => {
    confirm.askReason.mockResolvedValue('غلط في المورد');
    await open(confirmed, 'Update');
    button('اطلب إلغاء')!.click();
    await settle();
    backend.expectOne('/api/purchase-invoices/40/cancel-requests').flush(ok(null));
    await settle();
    answer({
      ...confirmed,
      cancelPending: { reason: 'غلط في المورد', requestedBy: 'منى', requestedAt: '2026-12-20T08:00:00Z' },
      actions: { ...confirmed.actions, canRequestCancel: false, requestCancelBlockedReason: 'الفاتورة عليها طلب إلغاء مستني' },
    });
    await settle();
    expect(text(root())).toContain('طلب إلغاء مستني الرد: «غلط في المورد»');
    expect(button('اطلب إلغاء')!.getAttribute('aria-disabled')).toBe('true');
  });

  it('backing out of the reason sends nothing', async () => {
    confirm.askReason.mockResolvedValue(null);
    await open(confirmed, 'Approve');
    button('إلغاء الفاتورة')!.click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/purchases/invoices/40');
  });

  it('a refused cancel reads the invoice again', async () => {
    confirm.askReason.mockResolvedValue('اتكررت');
    await open(confirmed, 'Approve');
    button('إلغاء الفاتورة')!.click();
    await settle();
    backend.expectOne('/api/purchase-invoices/40/cancel').flush(...refusal(409, 'Purchase.CancelInsufficient', 'المتاح أقل'));
    await settle();
    answer(confirmed);
    await settle();
    expect(button('إلغاء الفاتورة')).toBeDefined();
  });
});
