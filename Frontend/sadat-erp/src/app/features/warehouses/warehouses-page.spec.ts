import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { OpeningStockPage } from './opening-stock-page';
import { Warehouse } from './warehouses.models';
import { WarehousesPage } from './warehouses-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const warehouse = (id: number, name: string, more: Partial<Warehouse> = {}): Warehouse => ({
  id,
  name,
  nameAr: name,
  nameEn: null,
  isDefault: false,
  status: 'Active',
  keepers: [{ id: 'u-7', name: 'هاني رضا' }],
  productCount: 6,
  totalValue: 148600,
  runningCountId: null,
  canDeactivate: true,
  deactivateBlockedReason: null,
  ...more,
});
const list = [
  warehouse(1, 'السادات', { isDefault: true, canDeactivate: false, deactivateBlockedReason: 'المخزن الافتراضي' }),
  warehouse(4, 'الإسكندرية'),
];

describe('WarehousesPage (screen 35)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    ['Warehouses.View', 'Warehouses.Create', 'Warehouses.Update', 'Warehouses.Deactivate', 'Stock.View', 'Transfers.View'].forEach((code) =>
      held.add(`Inventory.${code}`),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'stores/warehouses', component: WarehousesPage },
            { path: 'stores/warehouses/:id/opening-stock', component: OpeningStockPage },
            { path: '**', children: [] },
          ],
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
  const button = (label: string, within: ParentNode) =>
    [...within.querySelectorAll<HTMLButtonElement>('button')].find((item) => text(item) === label);
  const card = (index: number) => root().querySelectorAll('.card')[index];

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(url = '/stores/warehouses', warehouses = list, includeInactive = false): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    flushList(warehouses, includeInactive);
    await settle();
  }

  function flushList(warehouses = list, includeInactive = false): void {
    backend.expectOne(`/api/warehouses?includeInactive=${includeInactive}`).flush(ok(warehouses));
  }

  async function menu(index: number): Promise<HTMLButtonElement[]> {
    card(index).querySelector<HTMLButtonElement>('sr-menu-button button')!.click();
    await settle();
    return [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')];
  }

  async function openDeactivate(preview: object): Promise<HTMLElement> {
    (await menu(1)).find((item) => text(item).includes('أوقف المخزن'))!.click();
    await settle();
    backend.expectOne('/api/warehouses/4/deactivate-preview').flush(ok(preview));
    await settle();
    return document.querySelector<HTMLElement>('sr-deactivate-modal')!;
  }

  it('shows the cards; the default cannot be deactivated and says why', async () => {
    await open();
    expect(text(card(0))).toContain('افتراضي');
    expect(text(card(1))).toContain('هاني رضا');
    expect(card(1).querySelector('a')!.getAttribute('href')).toBe('/stores/stock?warehouseId=4');
    const deactivate = (await menu(0)).find((item) => text(item).includes('أوقف المخزن'))!;
    expect(text(deactivate)).toContain('المخزن الافتراضي');
    expect(deactivate.getAttribute('aria-disabled') ?? String(deactivate.disabled)).toBe('true');
  });

  it('hides the value without the cost permission, and the actions without theirs', async () => {
    held.clear();
    await open('/stores/warehouses', [warehouse(4, 'الإسكندرية', { totalValue: null })]);
    expect(text(card(0))).not.toContain('ج.م');
    expect(root().querySelector('.card button, .card a')).toBeNull();
  });

  it('moves the stock to the picked warehouse, shows the transfer, then reads the list again', async () => {
    await open();
    const modal = await openDeactivate({
      itemCount: 6,
      totalQuantity: 254,
      totalValue: 148600,
      keeperNames: ['هاني رضا', 'سمير علي'],
      targets: [
        { id: 1, name: 'السادات' },
        { id: 2, name: 'القاهرة' },
      ],
    });
    expect(text(modal)).toContain('هاني رضا وسمير علي');
    const select = modal.querySelector('select')!;
    expect(select.value).toBe('1');
    select.value = '2';
    select.dispatchEvent(new Event('change'));
    button('انقل الرصيد وأوقف المخزن', modal)!.click();
    const call = backend.expectOne('/api/warehouses/4/deactivate');
    expect(call.request.body).toEqual({ targetWarehouseId: 2 });
    call.flush(ok({ transferId: 9, transferNumber: 'TR-0002' }));
    await settle();
    expect(text(modal)).toContain('TR-0002');
    expect(text(modal)).toContain('القاهرة');
    expect(button('اطبع الإذن', modal)).toBeDefined();
    button('خلصت', modal)!.click();
    await settle();
    flushList([list[0]]);
  });

  it('deactivates an empty warehouse without a target, and offers nothing when no warehouse can receive', async () => {
    await open();
    const modal = await openDeactivate({ itemCount: 3, totalQuantity: 5, totalValue: null, keeperNames: [], targets: [] });
    expect(button('انقل الرصيد وأوقف المخزن', modal)).toBeUndefined();
    button('رجوع', modal)!.click();
    await settle();
    flushList();
    await settle();

    const empty = await openDeactivate({ itemCount: 0, totalQuantity: 0, totalValue: 0, keeperNames: [], targets: [{ id: 1, name: 'السادات' }] });
    button('أوقف المخزن', empty)!.click();
    const call = backend.expectOne('/api/warehouses/4/deactivate');
    expect(call.request.body).toEqual({ targetWarehouseId: null });
    call.flush(ok({ transferId: null, transferNumber: null }));
    await settle();
    expect(button('اطبع الإذن', empty)).toBeUndefined();
    button('خلصت', empty)!.click();
    await settle();
    flushList();
  });

  it('keeps the keeper when editing, and shows a taken name under its field', async () => {
    await open();
    button('تعديل', card(1))!.click();
    await settle();
    const modal = document.querySelector<HTMLElement>('sr-warehouse-modal')!;
    button('احفظ', modal)!.click();
    await settle();
    const call = backend.expectOne('/api/warehouses/4');
    expect(call.request.body).toEqual({ nameAr: 'الإسكندرية', nameEn: null, keeperUserIds: ['u-7'], isDefault: false });
    call.flush(...refusal(409, 'Warehouse.NameTaken', 'الاسم ده موجود'));
    await settle();
    expect(text(modal.querySelector('sr-field')!)).toContain('الاسم ده موجود');
  });

  it('adds a second keeper, takes one off, and says why a keeper was refused (D150)', async () => {
    await open('/stores/warehouses', [list[0], warehouse(4, 'الإسكندرية', { keepers: [{ id: 'u-7', name: 'هاني رضا' }, { id: 'u-8', name: 'سمير علي' }] })]);
    expect(text(card(1))).toContain('هاني رضا وسمير علي');
    button('تعديل', card(1))!.click();
    await settle();
    const modal = document.querySelector<HTMLElement>('sr-warehouse-modal')!;
    const kept = () => [...modal.querySelectorAll('.keepers li')].map(text);
    const box = modal.querySelector<HTMLInputElement>('sr-combobox input')!;
    box.focus();
    box.dispatchEvent(new Event('focus'));
    await settle();
    backend.match((request) => request.url === '/api/lookups/users').forEach((request) =>
      request.flush(ok([{ id: 'u-9', name: 'منى سعد', categoryName: 'أمين مخزن' }])),
    );
    await settle();
    const option = document.querySelector<HTMLElement>('[role=option]')!;
    option.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true }));
    option.click();
    await settle();
    expect(kept()).toEqual(['هاني رضا ✕', 'سمير علي ✕', 'منى سعد ✕']);
    expect(box.value).toBe('');
    modal.querySelector<HTMLButtonElement>('.keepers button')!.click();
    await settle();
    button('احفظ', modal)!.click();
    await settle();
    const call = backend.expectOne('/api/warehouses/4');
    expect(call.request.body.keeperUserIds).toEqual(['u-8', 'u-9']);
    call.flush(...refusal(400, 'Warehouse.InvalidKeeper', 'مينفعش يبقى أمين'));
    await settle();
    expect(text(modal)).toContain('مينفعش يبقى أمين');
  });

  it('activates an inactive warehouse from its menu', async () => {
    const inactive = [list[0], warehouse(5, 'طنطا', { status: 'Inactive', keepers: [], canDeactivate: false })];
    await open('/stores/warehouses?inactive=true', inactive, true);
    // No stock link: the matrix refuses an inactive warehouse.
    expect(card(1).querySelector('a')).toBeNull();
    const items = await menu(1);
    expect(items.map(text)).toEqual(['شغّله تاني']);
    items[0].click();
    backend.expectOne('/api/warehouses/5/activate').flush(ok({ id: 5 }));
    await settle();
    flushList(inactive, true);
  });

  it('opens the opening stock of a working warehouse only', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/stores/warehouses/4/opening-stock');
    await settle();
    backend.expectOne('/api/lookups/warehouses?purpose=Any').flush(ok([{ id: 4, name: 'الإسكندرية', isDefault: false, isMine: false, status: 'Counting' }]));
    await settle();
    expect(root().querySelector('sr-import-flow')).toBeNull();
    expect(text(root())).toContain('عليه جرد شغال');
    expect(TestBed.inject(Router).url).toContain('opening-stock');
  });

  it('shows the journal entry the opening stock made', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/stores/warehouses/4/opening-stock');
    await settle();
    backend.expectOne('/api/lookups/warehouses?purpose=Any').flush(ok([{ id: 4, name: 'الإسكندرية', isDefault: false, isMine: false, status: 'Active' }]));
    await settle();
    const file = new File(['x'], 'opening.xlsx');
    const input = root().querySelector<HTMLInputElement>('input[type=file]')!;
    Object.defineProperty(input, 'files', { value: [file] });
    input.dispatchEvent(new Event('change'));
    backend.expectOne('/api/warehouses/4/opening-stock/preview').flush(
      ok({
        fileName: 'opening.xlsx',
        columns: [{ key: 'code', header: 'كود المنتج', required: true }],
        rows: [{ row: 2, values: { code: 'NL-200' }, errors: [] }],
        validCount: 1,
        invalidCount: 0,
      }),
    );
    await settle();
    root().querySelector<HTMLButtonElement>('sr-import-review button.primary, sr-import-review button.p')?.click();
    const adding = backend.match('/api/warehouses/4/opening-stock');
    expect(adding.length).toBe(1);
    adding[0].flush(ok({ added: 1, skipped: [], journalEntryNumber: 'JE-0003' }));
    await settle();
    expect(text(root())).toContain('JE-0003');
  });
});
