import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { StockMatrixPage } from './stock-matrix-page';
import { StockMatrix } from './stock.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const matrix: StockMatrix = {
  warehouses: [
    { id: 1, name: 'السادات' },
    { id: 2, name: 'القاهرة' },
    { id: 3, name: 'طنطا' },
  ],
  summary: { productCount: 2, warehouseCount: 3, attentionCells: 12 },
  rows: {
    items: [
      {
        productId: 12,
        name: 'خلاط نايل',
        code: 'NL-200',
        minStockPerWarehouse: 20,
        cells: [
          { warehouseId: 1, quantity: 240, status: 'Safe' },
          { warehouseId: 2, quantity: 0, status: 'Out' },
          { warehouseId: 3, quantity: null, status: 'NotStocked' },
        ],
        total: { quantity: 240, minTotal: 40, status: 'Safe', hint: 'Misdistributed', hintWarehouses: ['القاهرة'] },
      },
      {
        productId: 13,
        name: 'سيفون',
        code: 'SF-110',
        minStockPerWarehouse: 0,
        cells: [
          { warehouseId: 1, quantity: null, status: 'NotStocked' },
          { warehouseId: 2, quantity: null, status: 'NotStocked' },
          { warehouseId: 3, quantity: null, status: 'NotStocked' },
        ],
        total: { quantity: null, minTotal: 0, status: 'NotStocked', hint: null, hintWarehouses: [] },
      },
    ],
    page: 1,
    pageSize: 25,
    totalCount: 2,
    totalPages: 1,
  },
};

describe('StockMatrixPage (screen 30)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    ['Stock.View', 'Stock.Export', 'Products.View'].forEach((code) => held.add(`Inventory.${code}`));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'stores/stock', component: StockMatrixPage }, { path: '**', children: [] }]),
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
  const cells = (row: number) => [...root().querySelectorAll('tbody tr')[row].querySelectorAll('td')];

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(url = '/stores/stock', query = 'page=1&pageSize=25'): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne(`/api/stock/matrix?${query}`).flush(ok(matrix));
    backend.expectOne('/api/lookups/product-categories').flush(ok([{ id: 3, name: 'خلاطات' }]));
    backend.expectOne('/api/lookups/warehouses?purpose=Any').flush(
      ok([
        { id: 1, name: 'السادات', isDefault: true, isMine: false, status: 'Active' },
        { id: 9, name: 'القديم', isDefault: false, isMine: false, status: 'Inactive' },
      ]),
    );
    await settle();
  }

  it('shows a column per warehouse and opens the stock card of a cell', async () => {
    await open();
    expect([...root().querySelectorAll('th')].map(text).slice(1, 4)).toEqual(['السادات', 'القاهرة', 'طنطا']);
    const [, safe, out, none] = cells(0);
    expect(safe.querySelector('a')!.getAttribute('href')).toBe('/stores/products/12?warehouse=1');
    expect(text(out)).toContain('نفد');
    // Never held there: nothing to open.
    expect(none.querySelector('a')).toBeNull();
    expect(text(none)).toContain('مش متخزّن هنا');
  });

  it('says what the total needs, and where', async () => {
    await open();
    expect(text(cells(0)[4])).toContain('محتاج تحويل لـ: القاهرة');
    expect(root().querySelector('.total.move')).not.toBeNull();
    expect(text(cells(1)[4])).toContain('مش متخزّن في أي مخزن');
    expect(text(cells(1)[0])).toContain('من غير حد أدنى');
  });

  it('sends the filters in the URL, and does not offer an inactive warehouse', async () => {
    await open('/stores/stock?warehouseId=1&belowMin=true', 'warehouseId=1&belowMin=true&page=1&pageSize=25');
    expect(text(root().querySelector('sr-filter-bar')!)).not.toContain('القديم');
    const toggle = root().querySelector<HTMLButtonElement>('sr-filter-toggle button')!;
    expect(toggle.getAttribute('aria-pressed')).toBe('true');
    toggle.click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/stores/stock?warehouseId=1');
    backend.expectOne('/api/stock/matrix?warehouseId=1&page=1&pageSize=25').flush(ok(matrix));
  });

  it('has plain cells without the products permission, and no export without its own', async () => {
    held.delete('Inventory.Products.View');
    held.delete('Inventory.Stock.Export');
    await open();
    expect(root().querySelector('tbody a')).toBeNull();
    expect(root().querySelector('sr-export-button')).toBeNull();
  });

  it('exports every row of the filters with only the file type to choose', async () => {
    await open('/stores/stock?belowMin=true', 'belowMin=true&page=1&pageSize=25');
    root().querySelector<HTMLButtonElement>('sr-export-button button')!.click();
    await settle();
    const dialog = document.querySelector('sr-export-dialog')!;
    expect(dialog.querySelector('input')).toBeNull();
    dialog.querySelector<HTMLButtonElement>('sr-dialog-footer button')!.click();
    await settle();
    const call = backend.expectOne((request) => request.url === '/api/stock/matrix/export');
    expect(call.request.params.toString()).toBe('belowMin=true&format=excel');
    call.flush(new Blob());
  });
});
