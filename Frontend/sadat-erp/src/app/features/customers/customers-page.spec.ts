import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { CustomerDetails } from './customers.models';
import { CustomersPage } from './customers-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const row = (id: number, name: string, more: object = {}) => ({
  id,
  name,
  type: 'Merchant',
  phone: `0100000000${id}`,
  cityName: 'السادات',
  balance: 64200,
  points: 1860,
  status: 'Active',
  ...more,
});
const rows = [row(7, 'الحاج سيد'), row(8, 'مؤسسة النور', { balance: -3400 }), row(9, 'أبو زيد', { balance: 0, status: 'Suspended' })];
const regions = [
  { id: 5, name: 'المنوفية', cities: [{ id: 41, name: 'السادات' }] },
  { id: 6, name: 'الغربية', cities: [{ id: 51, name: 'طنطا' }, { id: 52, name: 'المحلة' }] },
];
const details: CustomerDetails = {
  id: 7,
  name: 'الحاج سيد',
  type: 'Merchant',
  phone: '01001234567',
  governorateId: 5,
  governorateName: 'المنوفية',
  cityId: 41,
  cityName: 'السادات',
  address: 'شارع الجيش',
  discounts: [
    { order: 1, special: 5, effective: 5 },
    { order: 2, special: null, effective: 3 },
    { order: 3, special: 0, effective: 0 },
  ],
  balance: 64200,
  points: 1860,
  status: 'Active',
  suspendedReason: null,
  lastLoginAt: null,
  createdAt: '2026-12-20T08:12:00Z',
  createdBy: 'هشام',
};

describe('CustomersPage (screen 26)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn(), askReason: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['View', 'ViewBalance', 'Create', 'Update', 'Import', 'Export', 'Deactivate'].forEach((action) => held.add(`Sales.Customers.${action}`));
    confirm.ask.mockReset();
    confirm.askReason.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'sales/customers', component: CustomersPage }, { path: '**', children: [] }], withComponentInputBinding()),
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
  const drawer = () => document.querySelector<HTMLElement>('sr-customer-drawer');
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

  const listCall = () => backend.expectOne((request) => request.url === '/api/customers');

  async function open(url = '/sales/customers'): Promise<URLSearchParams> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne('/api/lookups/regions').flush(ok(regions));
    const call = listCall();
    call.flush(ok({ items: rows, page: 1, pageSize: 25, totalCount: 3, totalPages: 1 }));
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
    backend.expectOne('/api/lookups/general-discounts').flush(ok({ first: 5, second: 3, third: 0 }));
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

  it('says each balance in words, links to the file, and sends the URL’s filters', async () => {
    const sent = await open('/sales/customers?search=x&type=Agent&governorateId=6&balance=Owes');
    expect([sent.get('search'), sent.get('type'), sent.get('governorateId'), sent.get('balance')]).toEqual(['x', 'Agent', '6', 'Owes']);
    expect([...root().querySelectorAll('sr-customer-balance')].map(text)).toEqual(['عليه ٦٤٬٢٠٠', 'ليه ٣٬٤٠٠', 'صفر']);
    expect(root().querySelector('tbody a')!.getAttribute('href')).toBe('/sales/customers/7');
    expect(text(root())).toContain('٣ عملاء');
  });

  it('another governorate drops the picked city', async () => {
    await open('/sales/customers?governorateId=6&cityId=51&page=2');
    [...root().querySelectorAll<HTMLButtonElement>('sr-filter-select button')].find((item) => text(item).startsWith('المحافظة'))!.click();
    await settle();
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')].find((item) => text(item) === 'المنوفية')!.click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/sales/customers?governorateId=5');
    listCall().flush(ok({ items: rows, page: 1, pageSize: 25, totalCount: 3, totalPages: 1 }));
    await settle();
  });

  it('without the permissions there is no money and no action', async () => {
    held.clear();
    held.add('Sales.Customers.View');
    await open();
    expect(root().querySelector('sr-customer-balance')).toBeNull();
    expect(text(root())).not.toContain('الرصيد المالي');
    expect(root().querySelector('.dots')).toBeNull();
    for (const label of ['+ عميل جديد', 'استيراد ▾', 'تصدير Excel / PDF']) {
      expect(button(label)).toBeUndefined();
    }
  });

  it('says whose the phone is, with their file, and saves another number', async () => {
    await open();
    button('+ عميل جديد')!.click();
    await openDrawer();
    expect(box('التاني').getAttribute('placeholder')).toBe('العام ٣٪');
    type('الاسم', 'محلات الشربيني');
    type('الموبايل', '٠١٠١١١٢٢٢٣٣');
    box('الموبايل').dispatchEvent(new Event('blur'));
    await settle();
    const check = backend.expectOne((request) => request.url === '/api/customers/phone-owner');
    expect(check.request.params.get('phone')).toBe('01011122233');
    check.flush(ok({ name: 'محلات أبو زيد', customerId: 12 }));
    await settle();
    expect(text(drawer()!)).toContain('الرقم ده متسجل قبل كده باسم «محلات أبو زيد»');
    const link = drawer()!.querySelector<HTMLAnchorElement>('.phone a')!;
    expect([link.getAttribute('href'), link.target]).toEqual(['/sales/customers/12', '_blank']);

    await save(); // the phone is taken and no type is picked: nothing is sent
    expect(text(drawer()!)).toContain('اختار النوع.');

    type('الموبايل', '01055566677');
    [...drawer()!.querySelectorAll<HTMLButtonElement>('[role=radio]')].find((item) => text(item) === 'وكيل')!.click();
    type('المحافظة', '6');
    await settle();
    await save();
    expect(text(drawer()!)).toContain('اختار المدينة كمان');
    expect(drawer()!.querySelector('.phone a')).toBeNull();
    type('المدينة', '52');
    type('الأول', '٤');
    await settle();
    await save();
    const call = backend.expectOne((request) => request.method === 'POST' && request.url === '/api/customers');
    expect(call.request.body).toEqual({
      name: 'محلات الشربيني',
      phone: '01055566677',
      type: 'Agent',
      cityId: 52,
      address: null,
      firstDiscount: 4,
      secondDiscount: null,
      thirdDiscount: null,
    });
    call.flush(ok({ id: 20 }));
    await settle();
    expect(drawer()).toBeNull();
    listCall().flush(ok({ items: rows, page: 1, pageSize: 25, totalCount: 3, totalPages: 1 }));
    await settle();
  });

  it('edits from the saved details; a phone somebody took meanwhile is said under it', async () => {
    await open();
    expect(await menu(0)).toEqual(['تعديل', 'أوقف العميل']);
    document.querySelector<HTMLButtonElement>('.sr-menu button')!.click();
    await settle();
    backend.expectOne('/api/customers/7').flush(ok(details));
    await openDrawer('/api/lookups/regions?includeCityId=41');
    expect([box('المحافظة').value, box('المدينة').value]).toEqual(['5', '41']);
    expect([box('الأول').value, box('التاني').value, box('التالت').value]).toEqual(['5', '', '0']);
    type('الموبايل', '01055566677');
    await save();
    backend
      .expectOne((request) => request.method === 'PUT' && request.url === '/api/customers/7')
      .flush(...refusal(409, 'Customer.PhoneTaken', 'الرقم ده متسجل قبل كده باسم «النور»'));
    await settle();
    const check = backend.expectOne((request) => request.url === '/api/customers/phone-owner');
    expect(check.request.params.get('exceptId')).toBe('7');
    check.flush(ok({ name: 'النور', customerId: 8 }));
    await settle();
    expect(text(drawer()!)).toContain('باسم «النور»');
    expect(drawer()!.querySelector('.phone a')!.getAttribute('href')).toBe('/sales/customers/8');
  });

  it('suspends with a reason, and brings back after asking', async () => {
    await open();
    confirm.askReason.mockResolvedValue('بطّل يدفع');
    await menu(0);
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')][1].click();
    await settle();
    const call = backend.expectOne('/api/customers/7/suspend');
    expect(call.request.body).toEqual({ reason: 'بطّل يدفع' });
    call.flush(ok({ id: 7 }));
    await settle();
    listCall().flush(ok({ items: rows, page: 1, pageSize: 25, totalCount: 3, totalPages: 1 }));
    await settle();

    confirm.ask.mockResolvedValue(true);
    expect(await menu(2)).toEqual(['تعديل', 'رجّع العميل']);
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')][1].click();
    await settle();
    backend.expectOne('/api/customers/9/reactivate').flush(ok({ id: 9 }));
    await settle();
    listCall().flush(ok({ items: rows, page: 1, pageSize: 25, totalCount: 3, totalPages: 1 }));
    await settle();
  });
});
