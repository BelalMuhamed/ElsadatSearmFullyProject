import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { unsavedChangesGuard } from '../../shared/forms/unsaved-changes';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { Department } from './departments.models';
import { DepartmentsPage } from './departments-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message = 'x') =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const department = (id: number, nameAr: string, more: Partial<Department> = {}): Department => ({
  id,
  name: nameAr,
  nameAr,
  nameEn: null,
  isActive: true,
  employees: 0,
  canDelete: true,
  ...more,
});
const departments = [
  department(1, 'الحسابات', { nameEn: 'Accounts', employees: 6, canDelete: false }),
  department(2, 'المخازن', { employees: 0 }),
  department(3, 'الأمن', { isActive: false, canDelete: false }),
];

describe('DepartmentsPage (D100)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['View', 'Create', 'Update', 'Delete'].forEach((action) => held.add(`HR.Departments.${action}`));
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'hr/departments', component: DepartmentsPage, canDeactivate: [unsavedChangesGuard] }]),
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
  const expectList = (data: unknown = departments) => backend.expectOne('/api/departments').flush(ok(data));

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/hr/departments');
    expectList();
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

  it('lists the departments with their employees, a stopped one marked', async () => {
    await open();
    const rows = all('tbody tr').map(text);
    expect(rows[0]).toContain('الحسابات');
    expect(rows[0]).toContain('Accounts');
    expect(rows[0]).toContain('٦');
    expect(rows[2]).toContain('موقوف');
  });

  it('adds a department in its own row; an empty name stays here', async () => {
    await open();
    button('+ قسم')!.click();
    await settle();
    expect(button('+ قسم')!.getAttribute('aria-disabled')).toBe('true');
    button('حفظ')!.click();
    await settle();
    expect(text(find('.cell-error'))).toBe('اكتب الاسم بالعربي.');
    backend.expectNone('/api/departments');

    const [nameAr, nameEn] = all('tr.sel input') as HTMLInputElement[];
    type(nameAr, ' الجودة ');
    type(nameEn, 'Quality');
    nameAr.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    await settle();
    const call = backend.expectOne({ method: 'POST', url: '/api/departments' });
    expect(call.request.body).toEqual({ nameAr: 'الجودة', nameEn: 'Quality' });
    call.flush(ok({ id: 9 }));
    await settle();
    expectList();
    await settle();
    expect(all('tr.sel').length).toBe(0);
  });

  it('renames a department and shows a taken name under the field', async () => {
    await open();
    all('tbody tr')[1].querySelector<HTMLButtonElement>('button')!.click(); // «تعديل» on المخازن
    await settle();
    const [nameAr] = all('tr.sel input') as HTMLInputElement[];
    expect(nameAr.value).toBe('المخازن');
    type(nameAr, 'الحسابات');
    button('حفظ')!.click();
    await settle();
    const call = backend.expectOne({ method: 'PUT', url: '/api/departments/2' });
    expect(call.request.body).toEqual({ nameAr: 'الحسابات', nameEn: null });
    call.flush(...refusal(409, 'Department.NameTaken', 'فيه قسم بنفس الاسم'));
    await settle();
    expect(text(find('.cell-error'))).toBe('فيه قسم بنفس الاسم');
  });

  it('locks deleting a department with employees, with the reason', async () => {
    await open();
    expect(await menu(all('tbody tr')[0])).toEqual(['وقّف', 'امسح عليه موظفين. وقّفه بدل ما تمسحه. [x]']);
  });

  it('asks before stopping, then stops', async () => {
    await open();
    confirm.ask.mockResolvedValue(true);
    await menu(all('tbody tr')[1]);
    document.querySelector<HTMLButtonElement>('.sr-menu button')!.click();
    await settle();
    expect(confirm.ask).toHaveBeenCalled();
    backend.expectOne({ method: 'POST', url: '/api/departments/2/deactivate' }).flush(ok({ id: 2 }));
    await settle();
    expectList();
  });

  it('asks before leaving a row with typed changes', async () => {
    await open();
    all('tbody tr')[1].querySelector<HTMLButtonElement>('button')!.click();
    await settle();
    expect(harness.routeDebugElement!.componentInstance.hasUnsavedChanges()).toBe(false);
    type(all('tr.sel input')[0] as HTMLInputElement, 'مخازن السادات');
    expect(harness.routeDebugElement!.componentInstance.hasUnsavedChanges()).toBe(true);
  });

  it('shows only what the user may do', async () => {
    held.clear();
    held.add('HR.Departments.View');
    await open();
    expect(button('+ قسم')).toBeUndefined();
    expect(button('تعديل')).toBeUndefined();
    expect(root().querySelector('.dots')).toBeNull();
  });
});
