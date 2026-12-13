import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { CompanyPage } from './company-page';
import { CompanyProfile } from './company.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message = 'x') =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const saved: CompanyProfile = {
  nameAr: 'السادات سيرم',
  nameEn: 'Sadat Searm',
  commercialRegister: '12345',
  taxCard: '14',
  address: null,
  phone: '048 260 1122',
  phone2: null,
  invoiceFooter: null,
  hasCustomLogo: false,
  vatRate: 14,
  rowVersion: 'v1',
  updatedByName: null,
  updatedAt: null,
};

describe('CompanyPage (screen 75)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    held.clear();
    held.add('Admin.CompanyProfile.View');
    held.add('Admin.CompanyProfile.Update');
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'admin/company', component: CompanyPage }]),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code) } },
        { provide: ConfirmService, useValue: confirm },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  const root = () => harness.routeNativeElement!.parentElement!;
  const input = (label: string) =>
    [...root().querySelectorAll('sr-field')].find((field) => field.querySelector('label')!.textContent!.includes(label))!.querySelector('input')!;
  const saveButton = () => root().querySelector<HTMLButtonElement>('button[type=submit]');

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(profile: CompanyProfile = saved): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/company');
    backend.expectOne('/api/company-profile').flush(ok(profile));
    backend.expectOne('/api/company-profile/logo').flush(new Blob(['png']));
    await settle();
  }

  function type(field: HTMLInputElement, value: string): void {
    field.value = value;
    field.dispatchEvent(new Event('input'));
  }

  it('fills the form with the saved details', async () => {
    await open();
    expect(input('الاسم بالعربي').value).toBe('السادات سيرم');
    expect(input('البطاقة الضريبية').value).toBe('14');
    expect(input('العنوان').value).toBe('');
  });

  it('saves the typed details over the version it read, empty ones as null', async () => {
    await open();
    type(input('العنوان'), ' مدينة السادات ');
    type(input('تليفون تاني'), '01001234500');
    saveButton()!.click();
    await settle();
    const call = backend.expectOne('/api/company-profile');
    expect(call.request.method).toBe('PUT');
    expect(call.request.body).toEqual({
      nameAr: 'السادات سيرم',
      nameEn: 'Sadat Searm',
      commercialRegister: '12345',
      taxCard: '14',
      address: 'مدينة السادات',
      phone: '048 260 1122',
      phone2: '01001234500',
      invoiceFooter: null,
      vatRate: 14,
      rowVersion: 'v1',
    });
    call.flush(ok({ ...saved, address: 'مدينة السادات', phone2: '01001234500', rowVersion: 'v2' }));
    await settle();
    expect((harness.routeDebugElement!.componentInstance as CompanyPage).hasUnsavedChanges()).toBe(false);
  });

  it('refuses a bad phone and an empty name before asking the server', async () => {
    await open();
    type(input('تليفون تاني'), 'abc');
    type(input('الاسم بالعربي'), '  ');
    saveButton()!.click();
    await settle();
    backend.expectNone('/api/company-profile');
    const errors = [...root().querySelectorAll('.errt')].map((error) => error.textContent!.trim());
    expect(errors).toContain('اكتب اسم الشركة بالعربي.');
    expect(errors).toContain('أرقام ومسافات و + و - بس، من ٥ لـ ٢٠.');
  });

  it('the VAT rate (M3, D10): shown, saved as a number, and refused above 100 or with three decimals', async () => {
    await open();
    expect(input('نسبة الضريبة').value).toBe('14');

    type(input('نسبة الضريبة'), '120');
    saveButton()!.click();
    await settle();
    backend.expectNone('/api/company-profile');
    expect([...root().querySelectorAll('.errt')].map((error) => error.textContent!.trim())).toContain('رقم من ٠ لـ ١٠٠، ورقمين بعد العلامة بالكتير.');

    type(input('نسبة الضريبة'), '14.125');
    saveButton()!.click();
    await settle();
    backend.expectNone('/api/company-profile');

    type(input('نسبة الضريبة'), ' 14.5 ');
    saveButton()!.click();
    await settle();
    const call = backend.expectOne('/api/company-profile');
    expect(call.request.body.vatRate).toBe(14.5);
    call.flush(ok({ ...saved, vatRate: 14.5, rowVersion: 'v2' }));
    await settle();
    expect(input('نسبة الضريبة').value).toBe('14.5');
  });

  it('offers to load the other version when someone saved first', async () => {
    await open();
    type(input('العنوان'), 'عنوان');
    confirm.ask.mockResolvedValue(true);
    saveButton()!.click();
    await settle();
    backend.expectOne('/api/company-profile').flush(...refusal(409, 'Common.ConcurrencyConflict'));
    await settle();
    expect(confirm.ask).toHaveBeenCalledOnce();
    backend.expectOne('/api/company-profile').flush(ok({ ...saved, address: 'عنوان تاني', rowVersion: 'v3' }));
    await settle();
    expect(input('العنوان').value).toBe('عنوان تاني');
  });

  it('keeps what is typed when the logo changes, and saves over the logo’s new version', async () => {
    await open();
    type(input('العنوان'), 'عنوان');
    const picker = root().querySelector<HTMLInputElement>('input[type=file]')!;
    Object.defineProperty(picker, 'files', { value: [new File(['x'], 'logo.png', { type: 'image/png' })] });
    picker.dispatchEvent(new Event('change'));
    await settle();
    backend.expectOne((request) => request.url === '/api/company-profile/logo' && request.method === 'PUT').flush(ok({ ...saved, hasCustomLogo: true, rowVersion: 'v2' }));
    await settle();
    backend.expectOne('/api/company-profile/logo').flush(new Blob(['png2']));
    await settle();
    expect(input('العنوان').value).toBe('عنوان');
    saveButton()!.click();
    await settle();
    const call = backend.expectOne('/api/company-profile');
    expect(call.request.body.rowVersion).toBe('v2');
    call.flush(ok({ ...saved, address: 'عنوان', hasCustomLogo: true, rowVersion: 'v3' }));
    await settle();
  });

  it('is read-only with the view permission alone', async () => {
    held.delete('Admin.CompanyProfile.Update');
    await open();
    expect(saveButton()).toBeNull();
    expect(root().querySelector('input[type=file]')).toBeNull();
    expect(input('الاسم بالعربي').readOnly).toBe(true);
  });
});
