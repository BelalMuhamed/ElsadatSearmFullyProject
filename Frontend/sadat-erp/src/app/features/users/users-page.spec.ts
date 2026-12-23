import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { SessionUser } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { ModalService } from '../../shared/ui/dialog/dialog.service';
import { TemporaryPasswordModal } from './temporary-password';
import { UserListItem } from './users.models';
import { UsersPage } from './users-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const employee: UserListItem = {
  id: 'u-2',
  fullName: 'محمد سعيد',
  login: 'mohamed.saeed',
  userType: 'Employee',
  isSuperAdmin: false,
  category: { id: 2, name: 'محاسب' },
  overrideCount: 2,
  status: 'Active',
  suspendedReason: null,
  deleted: false,
  lastLoginAt: new Date().toISOString(),
  lastLoginClient: 'App',
  pendingPasswordReset: true,
};
const suspended: UserListItem = {
  ...employee,
  id: 'u-3',
  fullName: 'يوسف هاني',
  overrideCount: 0,
  status: 'Suspended',
  suspendedReason: 'ساب الشغل',
  lastLoginAt: null,
  pendingPasswordReset: false,
};
const admin: UserListItem = { ...employee, id: 'u-9', fullName: 'هشام عادل', isSuperAdmin: true, overrideCount: 0, pendingPasswordReset: false };

describe('UsersPage (screen 10)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const me = signal<Partial<SessionUser> | null>(null);
  const auth = { user: me, can: (code: string) => held.has(code), sessionExpired: vi.fn() };
  const confirm = { ask: vi.fn(), askReason: vi.fn() };
  const modal = { open: vi.fn() };

  beforeEach(() => {
    localStorage.clear();
    held.clear();
    ['Admin.Users.View', 'Admin.Users.Delete', 'Admin.UserPermissions.View', 'Admin.PasswordResets.Approve'].forEach((c) => held.add(c));
    me.set({ id: 'u-1', isSuperAdmin: false });
    [auth.sessionExpired, confirm.ask, confirm.askReason, modal.open].forEach((mock) => mock.mockReset());
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'admin/users', component: UsersPage }], withComponentInputBinding()),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: ConfirmService, useValue: confirm },
        { provide: ModalService, useValue: modal },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
  });

  const root = () => harness.routeNativeElement!.parentElement!;
  const rows = () => [...root().querySelectorAll<HTMLElement>('tbody tr')];
  const button = (text: string, within: ParentNode = root()) =>
    [...within.querySelectorAll<HTMLElement>('button, a')].find((b) => b.textContent?.includes(text));
  const menuItems = () => [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')];

  // Not `whenStable`: a list still being read keeps the page unstable until its answer is flushed.
  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  const usersCall = (): TestRequest => backend.expectOne((r) => r.url === '/api/users');
  async function answer(items: UserListItem[]): Promise<void> {
    usersCall().flush(
      ok({ items, page: 1, pageSize: 20, totalCount: items.length, totalPages: 1, typeCounts: { all: 68, Employee: 24, Representative: 6, Customer: 18, Plumber: 20 } }),
    );
    await settle();
  }

  async function open(items: UserListItem[], query = ''): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/users' + query);
    await settle();
    backend.expectOne('/api/permission-categories').flush(ok([{ id: 2, name: 'محاسب', permissionCount: 41 }]));
    await answer(items);
  }

  async function openMenu(row: HTMLElement): Promise<void> {
    row.querySelector<HTMLButtonElement>('sr-menu-button button')!.click();
    await settle();
  }

  it('shows each account: category, exceptions, status and last sign-in', async () => {
    await open([employee, suspended]);
    expect(root().querySelector('.sub')!.textContent).toContain('٦٨ حساب');
    expect(root().querySelector('sr-seg')!.textContent).toContain('موظفين · ٢٤');
    const [first, second] = rows().map((row) => row.textContent!);
    expect(first).toContain('محمد سعيد');
    expect(first).toContain('mohamed.saeed');
    expect(first).toContain('+٢ استثناء');
    expect(first).toContain('نسي كلمة المرور');
    expect(first).toMatch(/التطبيق\s*·\s*النهارده/);
    expect(second).toContain('ساب الشغل');
    expect(second).toContain('لسه مدخلش');
  });

  it('opens a tab from the URL and puts a picked one there', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/users?type=Plumber');
    await settle();
    backend.expectOne('/api/permission-categories').flush(ok([]));
    const first = usersCall();
    expect(first.request.params.get('type')).toBe('Plumber');
    first.flush(ok({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0, typeCounts: {} }));
    await settle();
    button('موظفين')!.click();
    await settle();
    expect(TestBed.inject(Router).url).toContain('type=Employee');
    await answer([employee]);
  });

  it('shows only what my permissions allow', async () => {
    held.clear();
    held.add('Admin.Users.View');
    await open([employee, suspended]);
    expect(button('الصلاحيات', rows()[0])).toBeUndefined();
    expect(rows()[0].querySelector('sr-menu-button')).toBeNull();
    expect(button('رجّع الحساب')).toBeUndefined();
    expect(root().querySelector('sr-export-button')).toBeNull();
  });

  it('«+ مستخدم جديد» goes to the type’s own form, and says why the others are locked', async () => {
    held.add('Loyalty.Plumbers.View');
    held.add('Loyalty.Plumbers.Create');
    await open([employee]);
    button('+ مستخدم جديد')!.click();
    await settle();
    const [, , customer, plumber] = menuItems();
    expect(customer.textContent).toContain('مش معاك صلاحية تضيفه');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    plumber.click();
    expect(navigate).toHaveBeenCalledWith(['/loyalty/plumbers'], { queryParams: { new: 1 } });
  });

  it('suspends with a reason and reads the list again', async () => {
    await open([employee]);
    confirm.askReason.mockResolvedValue('إجازة طويلة');
    await openMenu(rows()[0]);
    menuItems().find((item) => item.textContent!.includes('أوقف الحساب'))!.click();
    await settle();
    const call = backend.expectOne('/api/users/u-2/suspend');
    expect(call.request.body).toEqual({ reason: 'إجازة طويلة' });
    call.flush(ok(null));
    await settle();
    await answer([{ ...employee, status: 'Suspended' }]);
    expect(rows()[0].textContent).toContain('موقوف');
  });

  it('backing out of the question does nothing', async () => {
    await open([suspended]);
    confirm.ask.mockResolvedValue(false);
    button('رجّع الحساب')!.click();
    await settle();
    backend.expectNone('/api/users/u-3/reactivate');
  });

  it('a failed action keeps the list as it is', async () => {
    await open([suspended]);
    confirm.ask.mockResolvedValue(true);
    button('رجّع الحساب')!.click();
    await settle();
    backend
      .expectOne('/api/users/u-3/reactivate')
      .flush({ isSuccess: false, statusCode: 409, code: 'X', message: 'مينفعش' }, { status: 409, statusText: 'x' });
    await settle();
    backend.expectNone((r) => r.url === '/api/users');
  });

  it('shows a new temporary password in its modal', async () => {
    await open([employee]);
    confirm.ask.mockResolvedValue(true);
    modal.open.mockReturnValue({ closed: of(undefined) });
    await openMenu(rows()[0]);
    menuItems().find((item) => item.textContent!.includes('كلمة مرور مؤقتة'))!.click();
    await settle();
    backend.expectOne('/api/users/u-2/temporary-password').flush(ok({ temporaryPassword: 'Ab-1234' }));
    await settle();
    expect(modal.open).toHaveBeenCalledWith(TemporaryPasswordModal, {
      data: { fullName: 'محمد سعيد', password: 'Ab-1234' },
      dismissible: false,
    });
    await answer([employee]);
  });

  it("locks what can't be done to myself or to a system administrator, with the reason", async () => {
    me.set({ id: 'u-2', isSuperAdmin: false });
    await open([employee, admin, { ...suspended, deleted: true }]);
    await openMenu(rows()[0]);
    const [password, signOut, suspend] = menuItems();
    expect(password.textContent).toContain('ملفي وتفضيلاتي');
    expect(signOut.getAttribute('aria-disabled')).not.toBe('true');
    expect(suspend.textContent).toContain('مينفعش توقف حسابك');
    signOut.click();
    confirm.ask.mockResolvedValue(false);
    await settle();

    await openMenu(rows()[1]);
    expect(menuItems().every((item) => item.getAttribute('aria-disabled') === 'true')).toBe(true);
    document.body.click();
    await settle();

    const back = button('رجّع الحساب')!;
    back.click();
    await settle();
    backend.expectNone('/api/users/u-3/reactivate');
  });

  it('ending my own sessions takes me to the login', async () => {
    me.set({ id: 'u-2', isSuperAdmin: false });
    await open([employee]);
    confirm.ask.mockResolvedValue(true);
    await openMenu(rows()[0]);
    menuItems()[1].click();
    await settle();
    backend.expectOne('/api/users/u-2/revoke-sessions').flush(ok(null));
    await settle();
    expect(auth.sessionExpired).toHaveBeenCalledOnce();
    await answer([employee]);
  });
});
