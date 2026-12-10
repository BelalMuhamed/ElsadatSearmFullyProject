import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { SessionUser } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { PermissionCatalog } from '../../core/permissions/permission-catalog';
import { unsavedChangesGuard } from '../../shared/forms/unsaved-changes';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { UserPermissions } from './user-permissions.models';
import { UserPermissionsPage } from './user-permissions-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const permission = (id: number, code: string, isBaseline = false) => ({ id, code, action: code.split('.')[2], isSensitive: false, isBaseline });

const catalog: PermissionCatalog = {
  actions: ['View', 'Create', 'Delete'],
  modules: [
    {
      code: 'Sales',
      name: 'المبيعات',
      screens: [
        {
          code: 'Sales.Invoices',
          name: 'فواتير البيع',
          permissions: [permission(1, 'Sales.Invoices.View'), permission(2, 'Sales.Invoices.Create'), permission(3, 'Sales.Invoices.Delete')],
        },
      ],
    },
    { code: 'Stock', name: 'المخازن', screens: [{ code: 'Stock.Items', name: 'الأصناف', permissions: [permission(5, 'Stock.Items.View')] }] },
    { code: 'Me', name: 'مساحتي', screens: [{ code: 'Me.Home', name: 'الرئيسية', permissions: [permission(9, 'Me.Home.View', true)] }] },
  ],
};

/** The category gives 1, 2 and 3; 3 was taken away from this user. */
const saved: UserPermissions = {
  user: { id: 'u-2', fullName: 'محمد سعيد', userType: 'Employee', login: 'mohamed.saeed', isSuperAdmin: false, department: 'الحسابات' },
  category: { id: 2, name: 'محاسب مبيعات', permissionCount: 3 },
  summary: { fromCategory: 3 },
  cells: [
    { permissionId: 1, source: 'Category' },
    { permissionId: 2, source: 'Category' },
    { permissionId: 3, source: 'Revoked' },
    { permissionId: 9, source: 'Baseline' },
  ],
  editable: [1, 3, 5],
  rowVersion: 'v1',
  pendingPasswordReset: null,
};

const history = {
  items: [
    {
      id: 7,
      at: '2026-12-01T10:00:00Z',
      by: 'هشام عادل',
      text: 'صلاحياته اتغيرت',
      changes: [
        { field: 'Category', old: 'مندوب', new: 'محاسب' },
        { field: 'Granted', old: 'Sales.Invoices.View', new: 'Sales.Invoices.View, Stock.Items.View' },
        { field: 'Revoked', old: 'Gone.Screen.View', new: null },
      ],
      note: null,
    },
  ],
  page: 1,
  pageSize: 10,
  totalCount: 1,
  totalPages: 1,
};

describe('UserPermissionsPage (screen 11)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const me = signal<Partial<SessionUser> | null>(null);
  const auth = { user: me, can: (code: string) => held.has(code), reloadAccess: vi.fn(() => of(undefined)) };
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    localStorage.clear();
    held.clear();
    ['Admin.Users.View', 'Admin.UserPermissions.View', 'Admin.UserPermissions.Update'].forEach((code) => held.add(code));
    me.set({ id: 'u-1', isSuperAdmin: false });
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'admin/users/:id', component: UserPermissionsPage, canDeactivate: [unsavedChangesGuard] },
            { path: 'elsewhere', children: [] },
          ],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth },
        { provide: ConfirmService, useValue: confirm },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
  });

  const root = () => harness.routeNativeElement!.parentElement!;
  const text = () => root().textContent!.replace(/\s+/g, ' ');
  const find = <T extends HTMLElement>(selector: string) => root().querySelector<T>(selector)!;
  const cell = (name: string) => find<HTMLButtonElement>(`.cell[aria-label^="${name}"]`);
  const state = (name: string) => cell(name).getAttribute('aria-label')!.split(': ')[1];
  const button = (label: string) => [...root().querySelectorAll('button')].find((b) => b.textContent?.includes(label));
  const summary = () => [...root().querySelectorAll('dd')].map((dd) => dd.textContent);

  // Not `whenStable`: what is still being read keeps the page unstable until it is flushed.
  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  const answerHistory = (data: unknown = { ...history, items: [], totalCount: 0 }) =>
    backend.expectOne((r) => r.url === '/api/users/u-2/permissions/history').flush(ok(data));

  async function open(data: UserPermissions = saved, query = '', historyData?: unknown): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/users/u-2' + query);
    if (held.has('Admin.Users.Update')) {
      backend.expectOne('/api/permission-categories').flush(
        ok([
          { id: 2, name: 'محاسب مبيعات', permissionCount: 3 },
          { id: 4, name: 'أمين مخزن', permissionCount: 1 },
        ]),
      );
    }
    backend.expectOne('/api/users/u-2/permissions').flush(ok(data));
    backend.expectOne('/api/permission-catalog').flush(ok(catalog));
    answerHistory(historyData);
    await settle();
  }

  async function press(name: string): Promise<void> {
    cell(name).click();
    await settle();
  }

  it('shows who it is and where each permission comes from', async () => {
    await open();
    expect(text()).toContain('موظف · الحسابات');
    expect(text()).toContain('محاسب مبيعات · ٣ صلاحية');
    expect(state('فواتير البيع · عرض')).toBe('من الفئة');
    expect(state('فواتير البيع · حذف')).toBe('متشالة منه');
    expect(summary()).toEqual(['٣', '+٠', '−١', '٢']);
  });

  it('opens the modules with exceptions and closes the rest', async () => {
    await open();
    const modules = [...root().querySelectorAll<HTMLButtonElement>('.module')];
    expect(modules.map((m) => m.getAttribute('aria-expanded'))).toEqual(['true', 'false', 'false']);
    expect(modules[0].textContent).toContain('٣ من الفئة · −١');
    expect(modules[1].textContent).toContain('زي الفئة بالظبط');
    expect(modules[2].textContent).toContain('مقفولة');
    modules[1].click();
    await settle();
    expect(state('الأصناف · عرض')).toBe('مش معاه');
  });

  it('a press goes to an exception and back, and the summary follows', async () => {
    await open();
    await press('فواتير البيع · عرض');
    expect(state('فواتير البيع · عرض')).toBe('متشالة منه');
    expect(summary()).toEqual(['٣', '+٠', '−٢', '١']);
    await press('فواتير البيع · عرض');
    expect(state('فواتير البيع · عرض')).toBe('من الفئة');
    expect(find('.save').getAttribute('aria-disabled')).toBe('true');
  });

  it("locks what I don't hold and what everyone has", async () => {
    await open();
    await press('فواتير البيع · إضافة');
    expect(state('فواتير البيع · إضافة')).toBe('من الفئة');
    expect(cell('فواتير البيع · إضافة').title).toContain('مش معاك');
    root().querySelectorAll<HTMLButtonElement>('.module')[2].click();
    await settle();
    await press('الرئيسية · عرض');
    expect(state('الرئيسية · عرض')).toBe('أساسية لكل الناس');
  });

  it('taking back an added permission says so, though it is one exception less', async () => {
    await open({ ...saved, cells: [...saved.cells, { permissionId: 5, source: 'Granted' }] });
    expect(root().querySelector('.pending')).toBeNull();
    expect(summary()).toEqual(['٣', '+١', '−١', '٣']);
    await press('الأصناف · عرض');
    expect(summary()).toEqual(['٣', '+٠', '−١', '٢']);
    expect(find('.pending').textContent).toContain('هتدّيله ٠ · هتشيل منه ١');
    await press('فواتير البيع · حذف'); // gives back what was taken away
    await press('فواتير البيع · عرض');
    expect(find('.pending').textContent).toContain('هتدّيله ١ · هتشيل منه ٢');
  });

  it('saves all the exceptions with the version it read', async () => {
    await open();
    root().querySelectorAll<HTMLButtonElement>('.module')[1].click();
    await settle();
    await press('الأصناف · عرض');
    find('.save').click();
    const call = backend.expectOne('/api/users/u-2/permissions');
    expect(call.request.method).toBe('PUT');
    expect(call.request.body).toEqual({ grants: [5], revokes: [3], rowVersion: 'v1' });
    call.flush(ok({ ...saved, cells: [...saved.cells, { permissionId: 5, source: 'Granted' }], rowVersion: 'v2' }));
    await settle();
    answerHistory(history);
    await settle();
    expect(state('الأصناف · عرض')).toBe('متضافة ليه');
    expect(find('.save').getAttribute('aria-disabled')).toBe('true');
    expect(find('[role=tab] .count').textContent).toBe('١');
  });

  it('«رجّعه لصلاحيات الفئة» drops the exceptions I may touch, unsaved', async () => {
    await open({ ...saved, cells: [...saved.cells, { permissionId: 5, source: 'Granted' }], editable: [1, 3] });
    find('.restore').click();
    await settle();
    expect(state('فواتير البيع · حذف')).toBe('من الفئة');
    expect(state('الأصناف · عرض')).toBe('متضافة ليه'); // not mine to take away
    expect(find('.save').getAttribute('aria-disabled')).toBeNull();
  });

  it('after someone else saved, offers the new version', async () => {
    await open();
    await press('فواتير البيع · عرض');
    confirm.ask.mockResolvedValue(true);
    find('.save').click();
    backend
      .expectOne('/api/users/u-2/permissions')
      .flush({ isSuccess: false, statusCode: 409, code: 'Common.ConcurrencyConflict', message: 'x' }, { status: 409, statusText: 'x' });
    await settle();
    expect(confirm.ask).toHaveBeenCalledOnce();
    backend.expectOne('/api/users/u-2/permissions').flush(ok({ ...saved, rowVersion: 'v2' }));
    backend.expectOne('/api/permission-catalog').flush(ok(catalog));
    answerHistory();
    await settle();
    expect(state('فواتير البيع · عرض')).toBe('من الفئة');
  });

  it('asks before leaving with changes not saved', async () => {
    await open();
    await press('فواتير البيع · عرض');
    confirm.ask.mockResolvedValueOnce(false);
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/elsewhere');
    expect(router.url).toBe('/admin/users/u-2');
    const closing = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(closing);
    expect(closing.defaultPrevented).toBe(true);
    me.set(null); // the session ended: nothing to save any more
    await router.navigateByUrl('/elsewhere');
    expect(router.url).toBe('/elsewhere');
    expect(confirm.ask).toHaveBeenCalledOnce();
  });

  it('is read only for my own permissions', async () => {
    me.set({ id: 'u-2', isSuperAdmin: false });
    held.add('Admin.PasswordResets.Approve');
    await open({ ...saved, editable: [] });
    expect(find('.read-only').textContent).toContain('محدش بيعدّل صلاحياته بنفسه');
    expect(root().querySelector('.save')).toBeNull();
    expect(root().querySelector('.password')).toBeNull();
    await press('فواتير البيع · عرض');
    expect(state('فواتير البيع · عرض')).toBe('من الفئة');
  });

  it('says so when there is no such user', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/users/u-2');
    // The other answer is dropped with the failure.
    backend.expectOne('/api/permission-catalog').flush(ok(catalog));
    answerHistory();
    backend
      .expectOne('/api/users/u-2/permissions')
      .flush({ isSuccess: false, statusCode: 404, code: 'User.NotFound', message: 'x' }, { status: 404, statusText: 'x' });
    await settle();
    expect(text()).toContain('المستخدم ده مش موجود');
  });

  describe('category (D88)', () => {
    beforeEach(() => held.add('Admin.Users.Update'));
    const pick = async (id: string) => {
      const box = find<HTMLSelectElement>('select');
      box.value = id;
      box.dispatchEvent(new Event('change'));
      await settle();
    };

    it('changes at once after a confirm', async () => {
      await open();
      expect(find<HTMLSelectElement>('select').value).toBe('2');
      confirm.ask.mockResolvedValue(true);
      await pick('4');
      const call = backend.expectOne('/api/users/u-2/category');
      expect(call.request.body).toEqual({ categoryId: 4 });
      call.flush(ok({ ...saved, category: { id: 4, name: 'أمين مخزن', permissionCount: 1 }, rowVersion: 'v2' }));
      await settle();
      answerHistory();
      await settle();
      expect(find<HTMLSelectElement>('select').value).toBe('4');
    });

    it('goes back when I change my mind, and is locked while there are changes not saved', async () => {
      await open();
      confirm.ask.mockResolvedValue(false);
      await pick('4');
      expect(find<HTMLSelectElement>('select').value).toBe('2');
      await press('فواتير البيع · عرض');
      expect(find<HTMLSelectElement>('select').disabled).toBe(true);
      expect(text()).toContain('احفظ تعديلات الصلاحيات الأول');
    });
  });

  it('a new temporary password shows once, and keeps what is not saved', async () => {
    held.add('Admin.PasswordResets.Approve');
    await open({ ...saved, pendingPasswordReset: { requestId: 5, requestedAt: new Date().toISOString() } });
    expect(find('.password').textContent).toContain('طلب استرجاع من محمد');
    await press('فواتير البيع · عرض');
    confirm.ask.mockResolvedValue(true);
    button('اعمل كلمة مرور مؤقتة')!.click();
    await settle();
    backend.expectOne('/api/users/u-2/temporary-password').flush(ok({ temporaryPassword: 'Sd-74kq-29Wn' }));
    await settle();
    backend.expectOne('/api/users/u-2/permissions').flush(ok({ ...saved, rowVersion: 'v2' }));
    await settle();
    expect(find('.password code').textContent).toBe('Sd-74kq-29Wn');
    expect(state('فواتير البيع · عرض')).toBe('متشالة منه');
    find('.save').click();
    const call = backend.expectOne('/api/users/u-2/permissions');
    expect(call.request.body).toEqual({ grants: [], revokes: [3, 1], rowVersion: 'v2' });
    call.flush(ok(saved));
    await settle();
    answerHistory();
  });

  it('the history names the permissions that came and went', async () => {
    await open(saved, '?tab=history', history);
    const entry = find('sr-user-history li').textContent!.replace(/\s+/g, ' ');
    expect(entry).toContain('هشام عادل');
    expect(entry).toContain('من «مندوب» لـ «محاسب»');
    expect(entry).toContain('اتضافتله: الأصناف · عرض');
    expect(entry).not.toContain('فواتير البيع'); // it was there before
    expect(entry).toContain('اتلغى استثناء الشيل: Gone.Screen.View');
  });
});
