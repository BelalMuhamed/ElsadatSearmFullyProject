import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { unsavedChangesGuard } from '../../shared/forms/unsaved-changes';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { ProductDetails } from './products.models';
import { ProductsPage } from './products-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const row = (id: number, name: string, more: object = {}) => ({
  id,
  code: `P-${id}`,
  name,
  categoryName: 'خلاطات',
  sellingPrice: 520,
  pointsPerUnit: 8,
  totalQuantity: 66.5,
  isActive: true,
  hasImage: false,
  ...more,
});
const rows = [row(12, 'خلاط نايل'), row(13, 'سيفون سلِم', { isActive: false })];
const pageOf = (items: unknown[]) => ({ items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 });
const categories = [
  { id: 3, name: 'خلاطات', nameAr: 'خلاطات', nameEn: 'Mixers', isActive: true, productCount: 2 },
  { id: 4, name: 'قديم', nameAr: 'قديم', nameEn: null, isActive: false, productCount: 0 },
];
const details: ProductDetails = {
  id: 12,
  code: 'P-12',
  name: 'خلاط نايل',
  nameAr: 'خلاط نايل',
  nameEn: null,
  categoryId: 3,
  categoryName: 'خلاطات',
  sellingPrice: 520,
  pointsPerUnit: 8,
  minStockPerWarehouse: 20,
  isActive: true,
  hasImage: false,
  codeLocked: true,
  warehouses: [],
};

describe('ProductsPage (screen 31)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['Products.View', 'Products.Create', 'Products.Update', 'Products.Import', 'Products.Export', 'ProductCategories.Manage'].forEach((code) =>
      held.add(`Inventory.${code}`),
    );
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'stores/products', component: ProductsPage, canDeactivate: [unsavedChangesGuard], runGuardsAndResolvers: 'paramsOrQueryParamsChange' },
            { path: '**', children: [] },
          ],
          withComponentInputBinding(),
        ),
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
  const drawer = () => document.querySelector<HTMLElement>('sr-product-drawer');
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();
  const button = (label: string, within: Element = root()) =>
    [...within.querySelectorAll<HTMLButtonElement>('button')].find((item) => text(item) === label);

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(url = '/stores/products', query = 'page=1&pageSize=25'): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne(`/api/products?${query}`).flush(ok(pageOf(rows)));
    backend.match('/api/product-categories').forEach((call) => call.flush(ok(categories)));
    await settle();
  }

  function type(control: string, value: string): void {
    const inputs = [...drawer()!.querySelectorAll('sr-field')];
    const field = inputs.find((item) => text(item.querySelector('label')!).startsWith(control))!;
    const element = field.querySelector<HTMLInputElement | HTMLSelectElement>('input, select')!;
    element.value = value;
    element.dispatchEvent(new Event(element instanceof HTMLSelectElement ? 'change' : 'input'));
    element.dispatchEvent(new Event('input'));
  }

  async function openDrawer(): Promise<void> {
    button('+ منتج جديد')!.click();
    await settle();
    backend.expectOne('/api/product-categories').flush(ok(categories));
    await settle();
  }

  async function menu(index: number, label: string): Promise<void> {
    root().querySelectorAll<HTMLButtonElement>('tbody .dots')[index].click();
    await settle();
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')].find((item) => text(item) === label)!.click();
    await settle();
  }

  it('shows the products with a link to each file; the filters come from the URL', async () => {
    await open('/stores/products?search=x&isActive=true', 'search=x&isActive=true&page=1&pageSize=25');
    const first = root().querySelector('tbody tr')!;
    expect(text(first)).toContain('٦٦٫٥');
    expect(first.querySelector('a')!.getAttribute('href')).toBe('/stores/products/12');
    expect(text(root())).toContain('منتجين');
  });

  it('without the permissions there is nothing to add, import, export or change', async () => {
    held.clear();
    held.add('Inventory.Products.View');
    await open();
    expect([...root().querySelectorAll('sr-page-header button, tbody button')]).toHaveLength(0);
  });

  it('asks for every required box, then adds the product and reads the list again', async () => {
    await open();
    await openDrawer();
    expect([...drawer()!.querySelectorAll('option')].map(text)).toEqual(['اختار', 'خلاطات']);

    button('احفظ المنتج', drawer()!)!.click();
    await settle();
    expect(drawer()!.querySelectorAll('.errt')).toHaveLength(5);

    type('الاسم بالعربي', 'صفاية نور');
    type('الكود', 'nr-010');
    type('التصنيف', '3');
    type('سعر البيع', '١٨٠');
    type('النقاط للقطعة', '٢');
    await settle();
    expect(text(drawer()!.querySelector('.preview')!)).toContain('NR-010 · ١٨٠ ج.م · ٢ نقطة');
    button('احفظ المنتج', drawer()!)!.click();
    await settle();
    const call = backend.expectOne({ method: 'POST', url: '/api/products' });
    expect(call.request.body).toEqual({
      nameAr: 'صفاية نور',
      nameEn: null,
      code: 'NR-010',
      categoryId: 3,
      sellingPrice: 180,
      pointsPerUnit: 2,
      minStockPerWarehouse: 0,
    });
    call.flush(ok({ id: 14 }));
    await settle();
    expect(drawer()).toBeNull();
    backend.expectOne('/api/products?page=1&pageSize=25').flush(ok(pageOf(rows)));
  });

  it('a taken code shows under the code, and leaving a typed form asks first', async () => {
    await open();
    await openDrawer();
    type('الاسم بالعربي', 'صفاية نور');
    type('الكود', 'P-12');
    type('التصنيف', '3');
    type('سعر البيع', '180');
    type('النقاط للقطعة', '2');
    await settle();
    button('احفظ المنتج', drawer()!)!.click();
    await settle();
    backend.expectOne({ method: 'POST', url: '/api/products' }).flush(...refusal(409, 'Product.CodeTaken', 'فيه منتج تاني بالكود ده'));
    await settle();
    expect([...drawer()!.querySelectorAll('.errt')].map(text)).toEqual(['فيه منتج تاني بالكود ده']);

    confirm.ask.mockResolvedValueOnce(false);
    button('إلغاء', drawer()!)!.click();
    await settle();
    expect(drawer()).not.toBeNull();
    confirm.ask.mockResolvedValueOnce(true);
    button('إلغاء', drawer()!)!.click();
    await settle();
    expect(drawer()).toBeNull();
  });

  it('editing a product that moved keeps its code locked and says why', async () => {
    await open();
    await menu(0, 'تعديل');
    backend.expectOne('/api/products/12').flush(ok(details));
    await settle();
    backend.expectOne('/api/product-categories').flush(ok(categories));
    await settle();
    const code = drawer()!.querySelector<HTMLInputElement>('input.code')!;
    expect(code.value).toBe('P-12');
    expect(code.readOnly).toBe(true);
    expect(text(drawer()!)).toContain('الكود اتقفل');
    expect(button('احفظ وضيف تاني', drawer()!)).toBeUndefined();
    button('إلغاء', drawer()!)!.click(); // nothing typed: closes without asking
    await settle();
    expect(drawer()).toBeNull();
    expect(confirm.ask).not.toHaveBeenCalled();
  });

  it('stopping asks first; bringing back does not', async () => {
    await open();
    confirm.ask.mockResolvedValueOnce(true);
    await menu(0, 'وقّف');
    backend.expectOne('/api/products/12/deactivate').flush(ok(null));
    await settle();
    backend.expectOne('/api/products?page=1&pageSize=25').flush(ok(pageOf(rows)));
    await settle();
    await menu(1, 'رجّع');
    backend.expectOne('/api/products/13/activate').flush(ok(null));
    await settle();
    backend.expectOne('/api/products?page=1&pageSize=25').flush(ok(pageOf(rows)));
    expect(confirm.ask).toHaveBeenCalledTimes(1);
  });

  it('the categories tab adds in its own row, and leaving it with a typed name asks', async () => {
    await open('/stores/products?tab=categories');
    expect(text(root())).toContain('التصنيف اللي عليه منتجات مينفعش يتمسح');
    button('+ تصنيف')!.click();
    await settle();
    const name = root().querySelector<HTMLInputElement>('tr.sel input')!;
    name.value = 'أحواض';
    name.dispatchEvent(new Event('input'));

    confirm.ask.mockResolvedValueOnce(false);
    await TestBed.inject(Router).navigateByUrl('/stores/products');
    await settle();
    expect(root().querySelector('tr.sel input')).not.toBeNull();

    button('حفظ')!.click();
    await settle();
    const call = backend.expectOne({ method: 'POST', url: '/api/product-categories' });
    expect(call.request.body).toEqual({ nameAr: 'أحواض', nameEn: null });
    call.flush(ok({ id: 5 }));
    await settle();
    backend.match('/api/product-categories').forEach((again) => again.flush(ok(categories)));
    backend.expectOne('/api/products?page=1&pageSize=25').flush(ok(pageOf(rows)));
    await settle();
    expect(root().querySelector('tr.sel input')).toBeNull();
  });
});
