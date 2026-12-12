import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { TestBed } from '@angular/core/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { unsavedChangesGuard } from '../../shared/forms/unsaved-changes';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { RegionsPage } from './regions-page';
import { City, Governorate } from './regions.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message = 'x') =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const city = (id: number, nameAr: string, more: Partial<City> = {}): City => ({
  id,
  name: nameAr,
  nameAr,
  nameEn: null,
  isActive: true,
  customers: 0,
  representatives: 0,
  canDelete: true,
  ...more,
});
const governorate = (id: number, nameAr: string, nameEn: string, cities: City[], more: Partial<Governorate> = {}): Governorate => ({
  id,
  name: nameAr,
  nameAr,
  nameEn,
  isActive: true,
  cities,
  ...more,
});
const list = [
  governorate(1, 'القاهرة', 'Cairo', []),
  governorate(7, 'الغربية', 'Gharbia', [
    city(31, 'طنطا', { nameEn: 'Tanta', customers: 18, representatives: 2, canDelete: false }),
    city(32, 'زفتى', { nameEn: 'Zefta', isActive: false }),
  ]),
];

describe('RegionsPage (screen 76)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['View', 'Create', 'Update', 'Delete'].forEach((action) => held.add(`Admin.Regions.${action}`));
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [{ path: 'admin/regions', component: RegionsPage, canDeactivate: [unsavedChangesGuard], runGuardsAndResolvers: 'paramsOrQueryParamsChange' }],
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
  const find = <T extends HTMLElement>(selector: string) => root().querySelector<T>(selector)!;
  const all = (selector: string) => [...root().querySelectorAll<HTMLElement>(selector)];
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();
  const button = (label: string) => all('button').find((b) => text(b) === label) as HTMLButtonElement | undefined;
  const expectList = (data: unknown = list) => backend.expectOne('/api/regions').flush(ok(data));

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(query = '?id=7'): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/regions' + query);
    expectList();
    await settle();
  }

  function type(input: HTMLInputElement, value: string): void {
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  /** A row's «⋯» menu, opened: each action and why it is locked. */
  async function menu(row: Element): Promise<string[]> {
    row.querySelector<HTMLButtonElement>('.dots')!.click();
    await settle();
    return [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')].map((b) => text(b) + (b.hasAttribute('aria-disabled') && b.getAttribute('aria-disabled') === 'true' ? ' [x]' : ''));
  }

  it('lists the governorates and the chosen one’s cities, a stopped city marked', async () => {
    await open();
    expect(all('.list a').map(text)).toEqual(['القاهرةCairo مفيش مدن', 'الغربيةGharbia مدينتين']);
    expect(find('.list a[aria-current]').textContent).toContain('الغربية');
    expect(text(find('.head h2'))).toBe('مدن الغربية');
    const rows = all('tbody tr').map(text);
    expect(rows[0]).toContain('طنطا');
    expect(rows[0]).toContain('Tanta');
    expect(rows[0]).toContain('١٨');
    expect(rows[1]).toContain('موقوفة');
  });

  it('starts on the first governorate when the URL names none', async () => {
    await open('');
    expect(text(find('.head h2'))).toBe('مدن القاهرة');
    expect(text(find('tbody'))).toContain('مفيش مدن هنا لسه');
  });

  it('adds a city in its own row and refuses an empty name before asking the server', async () => {
    await open();
    button('+ مدينة')!.click();
    await settle();
    const inputs = all('tr.sel input') as HTMLInputElement[];
    expect(inputs.length).toBe(2);
    button('حفظ')!.click();
    await settle();
    expect(text(find('.cell-error'))).toBe('اكتب الاسم بالعربي.');
    backend.expectNone('/api/regions/governorates/7/cities');

    type(inputs[0], ' سمنود ');
    type(inputs[1], 'Samannoud');
    button('حفظ')!.click();
    await settle();
    const call = backend.expectOne('/api/regions/governorates/7/cities');
    expect(call.request.body).toEqual({ nameAr: 'سمنود', nameEn: 'Samannoud' });
    call.flush(ok({ id: 40 }));
    await settle();
    expectList();
    await settle();
    expect(all('tr.sel').length).toBe(0);
  });

  it('shows a taken name under the field, and a later edit starts clean', async () => {
    await open();
    button('+ مدينة')!.click();
    await settle();
    type(all('tr.sel input')[0] as HTMLInputElement, 'طنطا');
    button('حفظ')!.click();
    await settle();
    backend.expectOne('/api/regions/governorates/7/cities').flush(...refusal(409, 'Region.CityNameTaken', 'فيه مدينة بنفس الاسم'));
    await settle();
    expect(text(find('.cell-error'))).toBe('فيه مدينة بنفس الاسم');

    button('إلغاء')!.click();
    await settle();
    all('tbody tr')[0].querySelector<HTMLButtonElement>('button')!.click(); // «تعديل» on طنطا
    await settle();
    expect(root().querySelector('.cell-error')).toBeNull();
    type(all('tr.sel input')[1] as HTMLInputElement, 'Tanta City');
    button('حفظ')!.click();
    await settle();
    const call = backend.expectOne('/api/regions/cities/31');
    expect(call.request.method).toBe('PUT');
    expect(call.request.body).toEqual({ nameAr: 'طنطا', nameEn: 'Tanta City' });
    call.flush(ok({ id: 31 }));
    await settle();
    expectList();
  });

  it('locks deleting a city that is in use, with the reason', async () => {
    await open();
    expect(await menu(all('tbody tr')[0])).toEqual(['وقّف', 'امسح عليها عملاء أو مناديب أو موردين. وقّفها بدل ما تمسحها. [x]']);
  });

  it('restarts a stopped city without asking', async () => {
    await open();
    const items = await menu(all('tbody tr')[1]);
    expect(items[0]).toBe('رجّع');
    document.querySelector<HTMLButtonElement>('.sr-menu button')!.click();
    await settle();
    expect(confirm.ask).not.toHaveBeenCalled();
    backend.expectOne('/api/regions/cities/32/activate').flush(ok({ id: 32 }));
    await settle();
    expectList();
  });

  it('asks before stopping a governorate, and locks deleting one with cities', async () => {
    await open();
    expect(await menu(find('.head'))).toEqual(['وقّف', 'امسح تحتها مدن. امسح مدنها الأول أو وقّف المحافظة. [x]']);
    confirm.ask.mockResolvedValue(true);
    document.querySelector<HTMLButtonElement>('.sr-menu button')!.click();
    await settle();
    expect(confirm.ask).toHaveBeenCalledOnce();
    backend.expectOne('/api/regions/governorates/7/deactivate').flush(ok({ id: 7 }));
    await settle();
    expectList();
  });

  it('asks before leaving a city with typed text for another governorate', async () => {
    await open();
    button('+ مدينة')!.click();
    await settle();
    type(all('tr.sel input')[0] as HTMLInputElement, 'سمنود');
    confirm.ask.mockResolvedValue(false);
    (all('.list a')[0] as HTMLAnchorElement).click();
    await settle();
    expect(confirm.ask).toHaveBeenCalledOnce();
    expect(text(find('.head h2'))).toBe('مدن الغربية');
  });

  it('shows only what the user may do', async () => {
    held.clear();
    held.add('Admin.Regions.View');
    await open();
    expect(button('+ محافظة')).toBeUndefined();
    expect(button('+ مدينة')).toBeUndefined();
    expect(button('تعديل')).toBeUndefined();
    expect(root().querySelector('.dots')).toBeNull();
  });
});
