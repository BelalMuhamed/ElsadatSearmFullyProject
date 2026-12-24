import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { PurchaseReceiptSlip } from './purchase-invoices.models';
import { PurchaseReceiptPage } from './purchase-receipt-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const slip: PurchaseReceiptSlip = {
  invoiceId: 40,
  number: 'PUR-0012',
  warehouseId: 2,
  warehouseName: 'مخزن طنطا',
  supplierName: 'مصنع الشرق',
  supplierInvoiceNumber: '7712',
  confirmedAt: '2026-12-20T08:00:00Z',
  confirmedBy: 'هشام',
  isCancelled: false,
  totalQuantity: 40,
  lines: [{ productId: 11, productCode: 'MX-1', productName: 'خلاط حوض', quantity: 40 }],
};

describe('PurchaseReceiptPage', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [{ path: 'purchases/invoices/:id/receipts/:warehouseId', component: PurchaseReceiptPage }, { path: '**', children: [] }],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code) } },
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

  async function open(): Promise<ReturnType<HttpTestingController['expectOne']>> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/purchases/invoices/40/receipts/2');
    await settle();
    return backend.expectOne('/api/purchase-invoices/40/receipts/2');
  }

  it('a keeper sees the goods, without a way to the invoice', async () => {
    (await open()).flush(ok(slip));
    await settle();
    expect(text(root())).toContain('إذن استلام PUR-0012 · مخزن طنطا');
    expect(text(root().querySelector('tbody tr')!)).toContain('خلاط حوض');
    expect(button('اطبع الإذن')).toBeDefined();
    expect(button('افتح الفاتورة')).toBeUndefined();
    expect(root().querySelector('a[href^="/purchases"]')).toBeNull();
  });

  it('says so when the invoice was cancelled, and links it for a viewer', async () => {
    held.add('Purchases.Invoices.View');
    (await open()).flush(ok({ ...slip, isCancelled: true }));
    await settle();
    expect(text(root())).toContain('الفاتورة دي اتلغت');
    expect(button('افتح الفاتورة')!.getAttribute('href')).toBe('/purchases/invoices/40');
  });

  it('answers not found to anyone else', async () => {
    (await open()).flush(...refusal(404, 'Purchase.NotFound', 'فاتورة الشراء دي مش موجودة'));
    await settle();
    expect(text(root())).toContain('مقدرناش نفتح إذن الاستلام');
    expect(button('حاول تاني')).toBeUndefined();
    expect(TestBed.inject(Router).url).toBe('/purchases/invoices/40/receipts/2');
  });
});
