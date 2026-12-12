import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { WritableSignal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { HolidayModal, HolidayModalData } from './holiday-modal';
import { Holiday } from './leave-types.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message = 'x') =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const eid: Holiday = { id: 2, name: 'عيد الفطر', nameAr: 'عيد الفطر', nameEn: 'Eid al-Fitr', fromDate: '2026-03-20', toDate: '2026-03-22', days: 3 };
const labourDay: Holiday = { id: 3, name: 'عيد العمال', nameAr: 'عيد العمال', nameEn: null, fromDate: '2026-05-01', toDate: '2026-05-01', days: 1 };

interface Typed {
  nameAr: string;
  nameEn: string;
  fromDate: string | null;
  toDate: string | null;
}

describe('HolidayModal', () => {
  let backend: HttpTestingController;
  let fixture: ComponentFixture<HolidayModal>;
  const close = vi.fn();
  const confirm = { ask: vi.fn() };
  const held = new Set<string>();

  function render(data: HolidayModalData) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogRef, useValue: { close, config: { ariaLabelledBy: 'holiday-title' } } },
        { provide: AuthService, useValue: { can: (code: string) => held.has(code) } },
        { provide: ConfirmService, useValue: confirm },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(HolidayModal);
    fixture.detectChanges();
  }

  beforeEach(() => {
    close.mockReset();
    confirm.ask.mockReset();
    held.clear();
    held.add('Admin.LeaveTypes.Delete');
  });

  afterEach(() => backend.verify());

  const el = () => fixture.nativeElement as HTMLElement;
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();
  const errors = () => [...el().querySelectorAll('.errt')].map(text);
  const model = () => (fixture.componentInstance as unknown as { model: WritableSignal<Typed> }).model;

  async function submit(): Promise<void> {
    el().querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await fixture.whenStable();
  }

  it('starts a one-day holiday with «لحد» empty, and a run with both days', () => {
    render({ holiday: labourDay, year: 2026 });
    expect(model()()).toEqual({ nameAr: 'عيد العمال', nameEn: '', fromDate: '2026-05-01', toDate: null });
    expect(el().textContent).toContain('سيبها فاضية لو العطلة يوم واحد.');
    TestBed.resetTestingModule();
    render({ holiday: eid, year: 2026 });
    expect(model()().toDate).toBe('2026-03-22');
    expect(el().textContent).toContain('٣ أيام');
  });

  it('refuses a missing first day, a last day before it and more than 30 days, before asking the server', async () => {
    render({ year: 2026 });
    model().set({ nameAr: 'عيد', nameEn: '', fromDate: null, toDate: null });
    await submit();
    expect(errors()).toEqual(['اختار أول يوم.']);
    model().set({ nameAr: 'عيد', nameEn: '', fromDate: '2026-03-22', toDate: '2026-03-20' });
    await submit();
    expect(errors()).toEqual(['آخر يوم قبل أول يوم.']);
    model().set({ nameAr: 'عيد', nameEn: '', fromDate: '2026-03-01', toDate: '2026-04-15' });
    await submit();
    expect(errors()[0]).toContain('30');
    backend.expectNone('/api/holidays');
  });

  it('adds a one-day holiday and closes with its first day', async () => {
    render({ year: 2027 });
    model().set({ nameAr: ' عيد الميلاد ', nameEn: 'Christmas', fromDate: '2027-01-07', toDate: null });
    await submit();
    const call = backend.expectOne({ method: 'POST', url: '/api/holidays' });
    expect(call.request.body).toEqual({ nameAr: 'عيد الميلاد', nameEn: 'Christmas', fromDate: '2027-01-07', toDate: null });
    call.flush(ok({ id: 9 }));
    await fixture.whenStable();
    expect(close).toHaveBeenCalledWith({ saved: '2027-01-07' });
  });

  it('shows the same holiday on the same day under the name', async () => {
    render({ holiday: eid, year: 2026 });
    await submit();
    backend.expectOne('/api/holidays/2').flush(...refusal(409, 'Holiday.Duplicate', 'العطلة دي متسجلة قبل كده في نفس اليوم'));
    await new Promise((done) => setTimeout(done));
    await fixture.whenStable();
    expect(errors()).toEqual(['العطلة دي متسجلة قبل كده في نفس اليوم']);
    expect(close).not.toHaveBeenCalled();
  });

  it('deletes after the confirm, only for whoever may', async () => {
    render({ holiday: eid, year: 2026 });
    confirm.ask.mockResolvedValue(true);
    [...el().querySelectorAll<HTMLButtonElement>('button')].find((b) => text(b) === 'امسح العطلة')!.click();
    await fixture.whenStable();
    backend.expectOne({ method: 'DELETE', url: '/api/holidays/2' }).flush(ok(null));
    await fixture.whenStable();
    expect(close).toHaveBeenCalledWith({ deleted: true });

    TestBed.resetTestingModule();
    held.clear();
    render({ holiday: eid, year: 2026 });
    expect(el().textContent).not.toContain('امسح العطلة');
  });
});
