import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { SupplierDetails } from './suppliers.models';
import { SuppliersPage } from './suppliers-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const row = (id: number, name: string, more: object = {}) => ({
  id,
  name,
  phone: `0100112233${id}`,
  cityName: 'العاشر من رمضان',
  balance: 214800,
  isActive: true,
  ...more,
});
const rows = [row(3, 'مصنع الشرق للخلاطات'), row(4, 'شركة النيل للخزف', { balance: -3400 }), row(5, 'الدولية للمعادن', { balance: 0, isActive: false })];
const answer = (totalPayable: number | null = 486200) => ({
  suppliers: { items: rows, page: 1, pageSize: 25, totalCount: 3, totalPages: 1 },
  summary: { supplierCount: 14, totalPayable },
});
const regions = [
  { id: 5, name: 'المنوفية', cities: [{ id: 41, name: 'السادات' }] },
  { id: 6, name: 'الغربية', cities: [{ id: 51, name: 'طنطا' }, { id: 52, name: 'المحلة' }] },
];
const details: SupplierDetails = {
  id: 3,
  name: 'مصنع الشرق للخلاطات',
  phone: '0223456789',
  governorateId: 5,
  governorateName: 'المنوفية',
  cityId: 41,
  cityName: 'السادات',
  address: 'المنطقة الصناعية',
  balance: 214800,
  isActive: true,
  createdAt: '2026-12-20T08:12:00Z',
  createdBy: 'هشام',
};

describe('SuppliersPage (screen 28)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['View', 'ViewBalance', 'Create', 'Update', 'Import', 'Export', 'Deactivate'].forEach((action) => held.add(`Purchases.Suppliers.${action}`));
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'purchases/suppliers', component: SuppliersPage }, { path: '**', children: [] }], withComponentInputBinding()),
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
  const drawer = () => document.querySelector<HTMLElement>('sr-supplier-drawer');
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

  const listCall = () => backend.expectOne((request) => request.url === '/api/suppliers');

  async function open(url = '/purchases/suppliers'): Promise<URLSearchParams> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne('/api/lookups/regions').flush(ok(regions));
    const call = listCall();
    call.flush(ok(answer()));
    await settle();
    return new URLSearchParams(call.request.params.toString());
  }

  function box(label: string): HTMLInputElement | HTMLSelectElement {
    const field = [...drawer()!.querySelectorAll('sr-field')].find((item) => text(item.querySelector('label')!).startsWith(label))!;
    return field.querySelector<HTMLInputElement | HTMLSelectElement>('input, select')!;
  }

  function type(label: string, value: string): void {
    const element = box(label);
    element.value = value;
    element.dispatchEvent(new Event('input'));
    element.dispatchEvent(new Event('change'));
  }

  async function openDrawer(regionsUrl = '/api/lookups/regions'): Promise<void> {
    await settle();
    backend.expectOne(regionsUrl).flush(ok(regions));
    await settle();
  }

  async function menu(index: number): Promise<string[]> {
    root().querySelectorAll<HTMLButtonElement>('tbody .dots')[index].click();
    await settle();
    return [...document.querySelectorAll('.sr-menu button')].map(text);
  }

  async function save(): Promise<void> {
    drawer()!.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await settle();
  }

  it('says each balance in words, links to the file, and shows the total over every supplier', async () => {
    const sent = await open('/purchases/suppliers?search=x&cityId=52&isActive=true');
    expect([sent.get('search'), sent.get('cityId'), sent.get('isActive')]).toEqual(['x', '52', 'true']);
    expect([...root().querySelectorAll('sr-supplier-balance')].map(text)).toEqual(['علينا ٢١٤٬٨٠٠', 'لينا ٣٬٤٠٠', 'صفر']);
    expect(root().querySelector('tbody a')!.getAttribute('href')).toBe('/purchases/suppliers/3');
    expect(text(root())).toContain('١٤ مورد · علينا ليهم ٤٨٦٬٢٠٠ ج.م');
  });

  it('«علينا ليهم بس» filters by what we owe, and a second press clears it', async () => {
    await open('/purchases/suppliers?page=2');
    const toggle = () => [...root().querySelectorAll<HTMLButtonElement>('sr-filter-toggle button')][0];
    toggle().click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/purchases/suppliers?balance=Payable');
    listCall().flush(ok(answer()));
    await settle();
    toggle().click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/purchases/suppliers');
    listCall().flush(ok(answer()));
    await settle();
  });

  it('without the permissions there is no money and no action', async () => {
    held.clear();
    held.add('Purchases.Suppliers.View');
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/purchases/suppliers');
    await settle();
    backend.expectOne('/api/lookups/regions').flush(ok(regions));
    listCall().flush(ok(answer(null)));
    await settle();
    expect(root().querySelector('sr-supplier-balance')).toBeNull();
    expect(text(root())).toContain('١٤ مورد');
    expect(text(root())).not.toContain('علينا');
    expect(root().querySelector('.dots')).toBeNull();
    for (const label of ['+ مورد جديد', 'استيراد ▾', 'تصدير Excel / PDF']) {
      expect(button(label)).toBeUndefined();
    }
  });

  it('says whose the phone is, with their file, and saves a landline', async () => {
    await open();
    button('+ مورد جديد')!.click();
    await openDrawer();
    type('الاسم', 'مؤسسة الأمل');
    type('الموبايل', '٠١٠٩٩٠٠١١٢٢');
    box('الموبايل').dispatchEvent(new Event('blur'));
    await settle();
    const check = backend.expectOne((request) => request.url === '/api/suppliers/phone-owner');
    expect(check.request.params.get('phone')).toBe('01099001122');
    check.flush(ok({ name: 'الأمل للبلاستيك', supplierId: 12 }));
    await settle();
    expect(text(drawer()!)).toContain('الرقم ده متسجل قبل كده باسم «الأمل للبلاستيك»');
    expect(drawer()!.querySelector('.phone a')!.getAttribute('href')).toBe('/purchases/suppliers/12');

    type('الموبايل', '0109900112'); // a mobile short of a digit isn't a landline
    await save();
    expect(text(drawer()!)).toContain('أو أرضي بكود المحافظة.');

    type('الموبايل', '02 2345-6789');
    type('المحافظة', '6');
    await settle();
    await save();
    expect(text(drawer()!)).toContain('اختار المدينة كمان');
    type('المدينة', '52');
    await settle();
    await save();
    const call = backend.expectOne((request) => request.method === 'POST' && request.url === '/api/suppliers');
    expect(call.request.body).toEqual({ name: 'مؤسسة الأمل', phone: '0223456789', cityId: 52, address: null });
    call.flush(ok({ id: 20 }));
    await settle();
    expect(drawer()).toBeNull();
    listCall().flush(ok(answer()));
    await settle();
  });

  it('edits from the saved details; a phone somebody took meanwhile is said under it', async () => {
    await open();
    expect(await menu(0)).toEqual(['تعديل', 'أوقف المورد']);
    document.querySelector<HTMLButtonElement>('.sr-menu button')!.click();
    await settle();
    backend.expectOne('/api/suppliers/3').flush(ok(details));
    await openDrawer('/api/lookups/regions?includeCityId=41');
    expect([box('المحافظة').value, box('المدينة').value]).toEqual(['5', '41']);
    type('الموبايل', '01055566677');
    await save();
    backend
      .expectOne((request) => request.method === 'PUT' && request.url === '/api/suppliers/3')
      .flush(...refusal(409, 'Supplier.PhoneTaken', 'الرقم ده متسجل قبل كده باسم «النيل»'));
    await settle();
    const check = backend.expectOne((request) => request.url === '/api/suppliers/phone-owner');
    expect(check.request.params.get('exceptId')).toBe('3');
    check.flush(ok({ name: 'النيل', supplierId: 4 }));
    await settle();
    expect(text(drawer()!)).toContain('باسم «النيل»');
    expect(drawer()!.querySelector('.phone a')!.getAttribute('href')).toBe('/purchases/suppliers/4');
  });

  it('stops and brings back after asking, without a reason', async () => {
    await open();
    confirm.ask.mockResolvedValue(true);
    await menu(0);
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')][1].click();
    await settle();
    backend.expectOne('/api/suppliers/3/deactivate').flush(ok({ id: 3 }));
    await settle();
    listCall().flush(ok(answer()));
    await settle();

    expect(await menu(2)).toEqual(['تعديل', 'رجّع المورد']);
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')][1].click();
    await settle();
    backend.expectOne('/api/suppliers/5/activate').flush(ok({ id: 5 }));
    await settle();
    listCall().flush(ok(answer()));
    await settle();
  });
});
