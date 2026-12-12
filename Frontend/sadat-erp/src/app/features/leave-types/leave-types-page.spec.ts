import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { unsavedChangesGuard } from '../../shared/forms/unsaved-changes';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { ModalService } from '../../shared/ui/dialog/dialog.service';
import { HolidayModal } from './holiday-modal';
import { Holiday, LeaveType } from './leave-types.models';
import { LeaveTypesPage } from './leave-types-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message = 'x') =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const leaveType = (id: number, nameAr: string, more: Partial<LeaveType> = {}): LeaveType => ({
  id,
  name: nameAr,
  nameAr,
  nameEn: null,
  annualDays: 21,
  isPaid: true,
  isActive: true,
  canDelete: true,
  ...more,
});
const types = [
  leaveType(1, 'اعتيادية', { nameEn: 'Annual', canDelete: false }),
  leaveType(4, 'بدون مرتب', { nameEn: 'Unpaid', annualDays: null, isPaid: false }),
  leaveType(5, 'دراسية', { annualDays: 10, isActive: false }),
];

const holiday = (id: number, nameAr: string, fromDate: string, toDate = fromDate): Holiday => ({ id, name: nameAr, nameAr, nameEn: null, fromDate, toDate, days: 1 });
const year2026 = {
  year: 2026,
  items: [holiday(1, 'عيد الثورة', '2026-01-25'), holiday(2, 'عيد الفطر', '2026-03-20', '2026-03-22'), holiday(3, 'عيد العمال', '2026-05-01')],
};

describe('LeaveTypesPage (screen 77)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };
  const modal = { open: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['View', 'Create', 'Update', 'Delete'].forEach((action) => held.add(`Admin.LeaveTypes.${action}`));
    confirm.ask.mockReset();
    modal.open.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [{ path: 'admin/leave-types', component: LeaveTypesPage, canDeactivate: [unsavedChangesGuard], runGuardsAndResolvers: 'paramsOrQueryParamsChange' }],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code) } },
        { provide: ConfirmService, useValue: confirm },
        { provide: ModalService, useValue: modal },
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
  const expectTypes = (data: unknown = types) => backend.expectOne('/api/leave-types').flush(ok(data));
  const expectHolidays = (url = '/api/holidays', data: unknown = year2026) => backend.expectOne(url).flush(ok(data));

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(query = ''): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/leave-types' + query);
    expectTypes();
    expectHolidays(query ? `/api/holidays${query}` : '/api/holidays');
    await settle();
  }

  function type(input: HTMLInputElement, value: string): void {
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function menu(row: Element): Promise<string[]> {
    row.querySelector<HTMLButtonElement>('.dots')!.click();
    await settle();
    return [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')].map(
      (b) => text(b) + (b.getAttribute('aria-disabled') === 'true' ? ' [x]' : ''),
    );
  }

  it('lists the types: «مفتوح» for no limit, paid or not, a stopped one marked', async () => {
    await open();
    const rows = all('tbody tr').map(text);
    expect(rows[0]).toContain('اعتيادية');
    expect(rows[0]).toContain('Annual');
    expect(rows[0]).toContain('٢١');
    expect(rows[0]).toContain('مدفوعة');
    expect(rows[1]).toContain('مفتوح');
    expect(rows[1]).toContain('مش مدفوعة');
    expect(rows[2]).toContain('موقوف');
  });

  it('adds a type in its own row: empty days are «مفتوح», Arabic digits are read, a bad number stays here', async () => {
    await open();
    button('+ نوع')!.click();
    await settle();
    const [nameAr, , days] = all('tr.sel input') as HTMLInputElement[];
    type(nameAr, 'وضع');
    type(days, '٤٠٠');
    button('حفظ')!.click();
    await settle();
    expect(text(find('.cell-error'))).toContain('365');
    backend.expectNone('/api/leave-types');

    type(days, '٩٠');
    find<HTMLButtonElement>('tr.sel [role="switch"]').click(); // not paid
    button('حفظ')!.click();
    await settle();
    const call = backend.expectOne({ method: 'POST', url: '/api/leave-types' });
    expect(call.request.body).toEqual({ nameAr: 'وضع', nameEn: null, annualDays: 90, isPaid: false });
    call.flush(ok({ id: 9 }));
    await settle();
    expectTypes();
    await settle();
    expect(all('tr.sel').length).toBe(0);
  });

  it('edits a type and shows a taken name under the field', async () => {
    await open();
    all('tbody tr')[1].querySelector<HTMLButtonElement>('button')!.click(); // «تعديل» on بدون مرتب
    await settle();
    const [nameAr, , days] = all('tr.sel input') as HTMLInputElement[];
    expect(days.value).toBe('');
    type(nameAr, 'اعتيادية');
    button('حفظ')!.click();
    await settle();
    const call = backend.expectOne('/api/leave-types/4');
    expect(call.request.body).toEqual({ nameAr: 'اعتيادية', nameEn: 'Unpaid', annualDays: null, isPaid: false });
    call.flush(...refusal(409, 'LeaveType.NameTaken', 'فيه نوع إجازة بنفس الاسم'));
    await settle();
    expect(text(find('.cell-error'))).toBe('فيه نوع إجازة بنفس الاسم');
  });

  it('locks deleting a type in use, with the reason', async () => {
    await open();
    expect(await menu(all('tbody tr')[0])).toEqual(['وقّف', 'امسح فيه موظفين عندهم رصيد أو طلبات منه. وقّفه بدل ما تمسحه. [x]']);
  });

  it('restarts a stopped type without asking', async () => {
    await open();
    const items = await menu(all('tbody tr')[2]);
    expect(items[0]).toBe('رجّع');
    document.querySelector<HTMLButtonElement>('.sr-menu button')!.click();
    await settle();
    expect(confirm.ask).not.toHaveBeenCalled();
    backend.expectOne('/api/leave-types/5/activate').flush(ok({ id: 5 }));
    await settle();
    expectTypes();
  });

  it('lists the year’s holidays with their days, and colours them on the 12 months', async () => {
    await open();
    expect(text(find('#holidays-heading'))).toBe('العطلات الرسمية ٢٠٢٦');
    expect(all('.list .holiday').map(text)).toEqual(['عيد الثورة٢٥ يناير', expect.stringMatching(/^عيد الفطر٢٠\s?–\s?٢٢ مارس$/), 'عيد العمال١ مايو']);
    const months = all('.month');
    expect(months.length).toBe(12);
    expect(months[2].querySelectorAll('i.on').length).toBe(3);
    expect(months[2].getAttribute('aria-label')).toBe('مارس · عطلات: ٣ أيام');
    expect(months[2].querySelector('i.on')!.getAttribute('title')).toBe('٢٠ مارس · عيد الفطر');
    // 1 January 2026 is a Thursday: five empty cells (Saturday to Wednesday) before it.
    expect(months[0].querySelectorAll('.grid i.blank').length).toBeGreaterThanOrEqual(5);
  });

  it('moves between years with the arrows, the year kept in the URL', async () => {
    await open();
    find<HTMLButtonElement>('.arrow.next').click();
    await settle();
    expectHolidays('/api/holidays?year=2027', { year: 2027, items: [] });
    await settle();
    expect(text(find('#holidays-heading'))).toBe('العطلات الرسمية ٢٠٢٧');
    expect(text(find('.holidays'))).toContain('مفيش عطلات متسجلة في السنة دي');
    expect(all('.month i.on').length).toBe(0);
  });

  it('opens a holiday in the modal and goes to the year it was saved in', async () => {
    await open();
    modal.open.mockReturnValue({ closed: of({ saved: '2027-01-07' }) });
    (all('.list .holiday')[1] as HTMLButtonElement).click();
    await settle();
    expect(modal.open).toHaveBeenCalledWith(HolidayModal, { data: { holiday: year2026.items[1], year: 2026 } });
    expectHolidays('/api/holidays?year=2027', { year: 2027, items: [holiday(7, 'عيد الميلاد', '2027-01-07')] });
    await settle();
    expect(text(find('#holidays-heading'))).toBe('العطلات الرسمية ٢٠٢٧');
  });

  it('shows only what the user may do', async () => {
    held.clear();
    held.add('Admin.LeaveTypes.View');
    await open();
    expect(button('+ نوع')).toBeUndefined();
    expect(button('+ عطلة')).toBeUndefined();
    expect(button('تعديل')).toBeUndefined();
    expect(root().querySelector('.dots')).toBeNull();
    expect(root().querySelector('button.holiday')).toBeNull();
  });
});
