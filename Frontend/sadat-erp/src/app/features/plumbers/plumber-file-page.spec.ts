import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { PlumberFilePage } from './plumber-file-page';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { PlumberDetails } from './plumbers.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const plumber: PlumberDetails = {
  id: 3,
  name: 'محمود رجب',
  phone: '01112345678',
  governorateId: 6,
  governorateName: 'الغربية',
  cityId: 51,
  cityName: 'طنطا',
  address: null,
  specialty: 'سبّاك صحي',
  licenseNumber: 'L-7',
  points: 40,
  hasAccount: false,
  canCreateAccount: true,
  createAccountBlockedReason: null,
  isActive: true,
  createdAt: '2026-12-20T08:12:00Z',
  createdBy: 'هشام فؤاد',
};

describe('PlumberFilePage (screen 46)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['Loyalty.Plumbers.View', 'Loyalty.Plumbers.Update'].forEach((code) => held.add(code));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'loyalty/plumbers/:id', component: PlumberFilePage }, { path: '**', children: [] }], withComponentInputBinding()),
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
  const all = (selector: string) => [...root().querySelectorAll<HTMLElement>(selector)];
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(url: string, answer: PlumberDetails = plumber): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne('/api/plumbers/3').flush(ok(answer));
    await settle();
  }

  it('makes a login after asking, then reads the file again', async () => {
    await open('/loyalty/plumbers/3');
    expect(text(root().querySelector('dl')!)).toContain('سبّاك صحي');
    confirm.ask.mockResolvedValue(true);
    all('.actions button')[0].click();
    await settle();
    backend.expectOne('/api/plumbers/3/account').flush(ok({ id: 3 }));
    await settle();
    backend.expectOne('/api/plumbers/3').flush(ok({ ...plumber, hasAccount: true, canCreateAccount: false }));
    await settle();
    expect(text(root().querySelector('.head')!)).toContain('ليه حساب على التطبيق');
    expect(all('.actions button').map(text)).toEqual(['عدّل البيانات']);
  });

  it('locks «اعمله حساب» with the server’s reason', async () => {
    confirm.ask.mockReset();
    await open('/loyalty/plumbers/3', { ...plumber, canCreateAccount: false, createAccountBlockedReason: 'الموبايل ده عليه حساب تاني' });
    const button = all('.actions button')[0];
    expect(text(root().querySelector('.head .actions')!)).toContain('الموبايل ده عليه حساب تاني');
    button.click();
    await settle();
    expect(confirm.ask).not.toHaveBeenCalled();
  });

  it('shows the points on their tab, empty until M12', async () => {
    await open('/loyalty/plumbers/3?tab=points');
    backend
      .expectOne((request) => request.url === '/api/plumbers/3/points')
      .flush(ok({ points: 40, fromInvoices: 0, entries: { items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 } }));
    await settle();
    expect(text(root())).toContain('مفيش حركة نقاط في الفترة دي');
  });

  it('an address that is not a plumber’s says so without asking the server', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/loyalty/plumbers/abc');
    await settle();
    expect(text(root())).toContain('السبّاك ده مش موجود.');
  });
});
