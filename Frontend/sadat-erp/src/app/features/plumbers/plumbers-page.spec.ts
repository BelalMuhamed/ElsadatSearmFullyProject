import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { PlumbersPage } from './plumbers-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const row = (id: number, name: string, more: object = {}) => ({
  id,
  name,
  phone: `0111234567${id}`,
  specialty: 'سباكة منزلية',
  cityName: 'طنطا',
  points: 40,
  hasAccount: false,
  isActive: true,
  ...more,
});
const rows = [row(3, 'محمود رجب', { hasAccount: true }), row(4, 'سعيد الشامي'), row(5, 'عادل حسن', { isActive: false })];
const answer = () => ({ items: rows, page: 1, pageSize: 25, totalCount: 195, totalPages: 8 });
const regions = [
  { id: 5, name: 'المنوفية', cities: [{ id: 41, name: 'السادات' }] },
  { id: 6, name: 'الغربية', cities: [{ id: 51, name: 'طنطا' }, { id: 52, name: 'المحلة' }] },
];
describe('PlumbersPage (M5-S6)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn(), askReason: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['View', 'Create', 'Update', 'Import', 'Export', 'Deactivate'].forEach((action) => held.add(`Loyalty.Plumbers.${action}`));
    confirm.ask.mockReset();
    confirm.askReason.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'loyalty/plumbers', component: PlumbersPage }, { path: '**', children: [] }], withComponentInputBinding()),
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
  const drawer = () => document.querySelector<HTMLElement>('sr-plumber-drawer');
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

  const listCall = () => backend.expectOne((request) => request.url === '/api/plumbers');

  async function open(url = '/loyalty/plumbers'): Promise<URLSearchParams> {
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

  const pick = (index: number) => root().querySelectorAll<HTMLInputElement>('tbody .pick input')[index].click();
  const accountsButton = () => button('اعملهم حسابات');

  it('shows the count the filters leave, who has a login, and links to the file', async () => {
    const sent = await open('/loyalty/plumbers?search=x&hasAccount=false&isActive=true');
    expect([sent.get('search'), sent.get('hasAccount'), sent.get('isActive')]).toEqual(['x', 'false', 'true']);
    expect(text(root())).toContain('١٩٥ سبّاك');
    expect([...root().querySelectorAll('tbody tr')].map((line) => text(line.querySelector('sr-chip')!))).toEqual(['ليه حساب', 'من غير حساب', 'من غير حساب']);
    expect(root().querySelector('tbody a')!.getAttribute('href')).toBe('/loyalty/plumbers/3');
  });

  it('without the permissions there is no action and nothing to pick', async () => {
    held.clear();
    held.add('Loyalty.Plumbers.View');
    await open();
    expect(root().querySelector('.dots')).toBeNull();
    expect(root().querySelector('.pick')).toBeNull();
    expect(button('+ سبّاك جديد')).toBeUndefined();
    expect(text(root())).not.toContain('استيراد من Excel');
  });

  it('adds with the name and the phone alone; a taken licence is said under it', async () => {
    await open();
    button('+ سبّاك جديد')!.click();
    await openDrawer();
    type('الاسم', 'إبراهيم شوقي');
    type('الموبايل', '0223456789'); // a landline isn't enough: the phone is the login
    await save();
    expect(text(drawer()!)).toContain('الموبايل لازم ١١ رقم');
    type('الموبايل', '٠١٢ ٢٣٤٥ ٦٧٨٩');
    type('رقم الرخصة', 'L-7');
    await save();
    const post = () => backend.expectOne((request) => request.method === 'POST' && request.url === '/api/plumbers');
    const call = post();
    expect(call.request.body).toEqual({ name: 'إبراهيم شوقي', phone: '01223456789', cityId: null, address: null, specialty: null, licenseNumber: 'L-7' });
    call.flush(...refusal(409, 'Plumber.LicenseTaken', 'رقم الرخصة ده متسجل باسم «عادل»'));
    await settle();
    expect(text(box('رقم الرخصة').closest('sr-field')!)).toContain('باسم «عادل»');
    type('رقم الرخصة', '');
    await save();
    post().flush(ok({ id: 20 }));
    await settle();
    expect(drawer()).toBeNull();
    listCall().flush(ok(answer()));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/loyalty/plumbers');
  });

  it('from «+ مستخدم جديد» the form opens by itself, and saving goes on to the file', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/loyalty/plumbers?new=1');
    await settle();
    // The list's filters and the form each ask for the regions.
    backend.match('/api/lookups/regions').forEach((call) => call.flush(ok(regions)));
    listCall().flush(ok(answer()));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/loyalty/plumbers');
    type('الاسم', 'إبراهيم');
    type('الموبايل', '01223456789');
    await save();
    backend.expectOne((request) => request.method === 'POST' && request.url === '/api/plumbers').flush(ok({ id: 20 }));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/loyalty/plumbers/20');
  });

  it('asks for a reason only when the plumber has a login', async () => {
    await open();
    confirm.askReason.mockResolvedValue('ساب المهنة');
    expect(await menu(0)).toEqual(['تعديل', 'أوقف السبّاك']);
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')][1].click();
    await settle();
    const withLogin = backend.expectOne('/api/plumbers/3/deactivate');
    expect(withLogin.request.body).toEqual({ reason: 'ساب المهنة' });
    withLogin.flush(ok({ id: 3 }));
    await settle();
    listCall().flush(ok(answer()));
    await settle();

    confirm.ask.mockResolvedValue(true);
    expect(await menu(1)).toEqual(['تعديل', 'اعمله حساب', 'أوقف السبّاك']);
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')][2].click();
    await settle();
    const without = backend.expectOne('/api/plumbers/4/deactivate');
    expect(without.request.body).toEqual({ reason: null });
    without.flush(ok({ id: 4 }));
    await settle();
    listCall().flush(ok(answer()));
    await settle();
    expect(await menu(2)).toEqual(['تعديل', 'رجّع السبّاك']);
  });

  it('makes logins for the picked, and says who was refused and why', async () => {
    await open();
    expect(accountsButton()).toBeUndefined();
    pick(0);
    pick(1);
    await settle();
    expect(text(root())).toContain('متحدد سبّاكين اتنين');
    confirm.ask.mockResolvedValue(true);
    accountsButton()!.click();
    await settle();
    const call = backend.expectOne('/api/plumbers/accounts');
    expect(call.request.body).toEqual({ ids: [3, 4] });
    call.flush(
      ok([
        { id: 3, name: 'محمود رجب', succeeded: false, code: 'Plumber.HasAccount', message: 'السبّاك ده ليه حساب أصلًا' },
        { id: 4, name: 'سعيد الشامي', succeeded: true, code: null, message: null },
      ]),
    );
    await settle();
    listCall().flush(ok(answer()));
    await settle();
    expect([...root().querySelectorAll('.failures li')].map(text)).toEqual(['محمود رجب: السبّاك ده ليه حساب أصلًا']);
    expect(accountsButton()).toBeUndefined();
  });

  it('backing out, or a failed request, keeps what was picked', async () => {
    await open();
    pick(1);
    await settle();
    confirm.ask.mockResolvedValueOnce(false).mockResolvedValueOnce(true);
    accountsButton()!.click();
    await settle();
    accountsButton()!.click();
    await settle();
    backend.expectOne('/api/plumbers/accounts').flush(...refusal(500, 'Common.ServerError', 'x'));
    await settle();
    expect(accountsButton()).toBeDefined();
  });
});
