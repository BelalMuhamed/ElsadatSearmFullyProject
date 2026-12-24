import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ProductDetails, StockCard } from './products.models';
import { ProductFilePage } from './product-file-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const product: ProductDetails = {
  id: 12,
  code: 'NL-200',
  name: 'خلاط نايل',
  nameAr: 'خلاط نايل',
  nameEn: 'Nile Mixer',
  categoryId: 3,
  categoryName: 'خلاطات',
  sellingPrice: 520,
  pointsPerUnit: 8,
  minStockPerWarehouse: 20,
  isActive: true,
  hasImage: false,
  codeLocked: true,
  warehouses: [
    { warehouseId: 1, name: 'السادات', quantity: 32, status: 'Safe', avgCost: null, value: null, outSince: null },
    { warehouseId: 2, name: 'القاهرة', quantity: 0, status: 'Out', avgCost: null, value: null, outSince: '2026-10-18' },
  ],
};

const card = (page = 1): StockCard => ({
  openingBalance: 24,
  closingBalance: 16,
  lines: {
    items: [
      {
        id: 90,
        occurredAt: '2026-10-04T08:12:00Z',
        type: 'OpeningBalance',
        typeLabel: 'رصيد افتتاحي',
        documentNumber: 'JE-0003',
        document: { kind: 'JournalEntry', id: 3 },
        in: 20,
        out: null,
        balance: 44,
        unitCost: null,
        by: 'عمرو',
      },
      {
        id: 91,
        occurredAt: '2026-10-05T08:12:00Z',
        type: 'TransferOut',
        typeLabel: 'تحويل صادر لـ القاهرة',
        documentNumber: 'TR-0001',
        document: { kind: 'StockTransfer', id: 1 },
        in: null,
        out: 12.5,
        balance: 31.5,
        unitCost: null,
        by: null,
      },
    ],
    page,
    pageSize: 25,
    totalCount: 2,
    totalPages: 1,
  },
});

describe('ProductFilePage (screen 32)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    ['Inventory.Products.View', 'Inventory.Stock.View', 'Accounting.JournalEntries.View'].forEach((code) => held.add(code));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'stores/products/:id', component: ProductFilePage }, { path: '**', children: [] }], withComponentInputBinding()),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code) } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  const root = () => harness.routeNativeElement!.parentElement!;
  const all = (selector: string) => [...root().querySelectorAll<HTMLElement>(selector)];
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();

  /** The cards' words: their parts are stacked, with no space between them in the text. */
  const cards = (selector = '.warehouses button') => all(selector).map((item) => [...item.children].map(text).join(' '));

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(url: string, answer: ProductDetails = product): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne('/api/products/12').flush(ok(answer));
    await settle();
  }

  const cardCall = (warehouse: number) =>
    backend.expectOne((request) => request.url === '/api/stock/card' && request.params.get('warehouseId') === String(warehouse));

  it('shows each warehouse with its status, and opens the first one’s card', async () => {
    await open('/stores/products/12');
    expect(cards()).toEqual(['السادات ٣٢ سليم · الحد ٢٠', 'القاهرة ٠ نفد من ١٨ أكتوبر']);
    cardCall(1).flush(ok(card()));
    await settle();
    const rows = all('tbody tr').map(text);
    expect(rows[0]).toContain('رصيد أول المدة');
    expect(rows[0]).toContain('٢٤');
    expect(rows[2]).toContain('١٢٫٥');
    expect(all('tbody a').map((link) => link.getAttribute('href'))).toEqual(['/accounts/journal/3']); // no transfers permission
    expect(text(root())).not.toContain('تكلفة الوحدة');
    expect(text(root())).not.toContain('عدّل المنتج');
  });

  describe('a purchase on the card', () => {
    const bought = () => {
      const answer = card();
      const [first, ...rest] = answer.lines.items;
      return ok({ ...answer, lines: { ...answer.lines, items: [{ ...first, document: { kind: 'PurchaseInvoice', id: 40 } }, ...rest] } });
    };
    const links = () => all('tbody a').map((link) => link.getAttribute('href'));

    it('opens the invoice for who may view it', async () => {
      held.add('Purchases.Invoices.View');
      await open('/stores/products/12');
      cardCall(1).flush(bought());
      await settle();
      expect(links()).toEqual(['/purchases/invoices/40']);
    });

    it.each([
      [true, ['/purchases/invoices/40/receipts/1']],
      [false, []],
    ])('without that permission: keeper of the warehouse = %s', async (isMine, expected) => {
      await open('/stores/products/12');
      cardCall(1).flush(bought());
      await settle();
      backend.expectOne((request) => request.url === '/api/lookups/warehouses').flush(ok([{ id: 1, name: 'السادات', isMine }]));
      await settle();
      expect(links()).toEqual(expected);
    });
  });

  it('picking another warehouse reads its card for the same days', async () => {
    await open('/stores/products/12?from=2026-10-01&to=2026-10-19');
    cardCall(1).flush(ok(card()));
    await settle();
    all('.warehouses button')[1].click();
    await settle();
    const call = cardCall(2);
    expect(call.request.params.get('from')).toBe('2026-10-01');
    expect(call.request.params.get('to')).toBe('2026-10-19');
    call.flush(ok(card()));
    await settle();
    expect(cards('.warehouses button.on')).toEqual(['القاهرة ٠ نفد من ١٨ أكتوبر']);
  });

  it('page 2 has no opening row', async () => {
    await open('/stores/products/12?page=2');
    cardCall(1).flush(ok(card(2)));
    await settle();
    expect(text(root().querySelector('tbody')!)).not.toContain('رصيد أول المدة');
  });

  it('without the stock permission there is no stock card; a new product says it is nowhere yet', async () => {
    held.delete('Inventory.Stock.View');
    await open('/stores/products/12');
    expect(all('sr-stock-card-table')).toHaveLength(0);
    expect(all('.warehouses button')[0].hasAttribute('disabled')).toBe(true);
  });

  it('a product never stocked says so', async () => {
    await open('/stores/products/12', { ...product, warehouses: [] });
    expect(text(root())).toContain('المنتج لسه مدخلش أي مخزن');
  });
});
