import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { PermissionCatalog } from '../../core/permissions/permission-catalog';
import { unsavedChangesGuard } from '../../shared/forms/unsaved-changes';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { NewCategoryPage } from './new-category-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const permission = (id: number, code: string, isSensitive = false) => ({ id, code, action: code.split('.')[2], isSensitive, isBaseline: false });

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
          permissions: [permission(1, 'Sales.Invoices.View'), permission(2, 'Sales.Invoices.Create'), permission(3, 'Sales.Invoices.Delete', true)],
        },
      ],
    },
  ],
};
const row = (id: number, name: string, permissionCount: number) => ({ id, name, description: null, userCount: 0, permissionCount, forNewAccounts: false });
const list = [row(1, 'محاسب مبيعات', 2), row(2, 'أمين مخزن', 1)];
const category = (id: number, permissionIds: number[]) => ({ id, nameAr: 'x', nameEn: null, description: null, permissionIds, userCount: 0, editable: [], rowVersion: 'v1' });

describe('NewCategoryPage (screen 13)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = signal<ReadonlySet<string>>(new Set());
  const confirm = { ask: vi.fn() };
  const everything = () => new Set(['Sales.Invoices.View', 'Sales.Invoices.Create', 'Sales.Invoices.Delete']);

  beforeEach(() => {
    localStorage.clear();
    held.set(everything());
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'admin/permission-categories/new', component: NewCategoryPage, canDeactivate: [unsavedChangesGuard] },
            { path: 'admin/permission-categories', children: [] },
          ],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held().has(code) } },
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
  const find = <T extends HTMLElement>(selector: string) => root().querySelector<T>(selector)!;
  const text = (selector: string) => find(selector).textContent!.replace(/\s+/g, ' ').trim();
  const cell = (action: string) => find<HTMLButtonElement>(`.cell[aria-label^="فواتير البيع · ${action}"]`);
  const state = (action: string) => cell(action).getAttribute('aria-label')!.split(': ')[1];
  const radio = (value: string) => find<HTMLInputElement>(`input[value=${value}]`);
  const expectSource = (id: number, permissionIds: number[]) => backend.expectOne(`/api/permission-categories/${id}`).flush(ok(category(id, permissionIds)));

  // Not `whenStable`: what is still being read keeps the page unstable until it is flushed.
  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(query = ''): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/permission-categories/new' + query);
    backend.expectOne('/api/permission-catalog').flush(ok(catalog));
    backend.expectOne('/api/permission-categories').flush(ok(list));
    await settle();
  }

  async function press(action: string): Promise<void> {
    cell(action).click();
    await settle();
  }

  async function type(selector: string, value: string): Promise<void> {
    const box = find<HTMLInputElement>(selector);
    box.value = value;
    box.dispatchEvent(new Event('input'));
    await settle();
  }

  it('starts empty, names the sensitive ones, and saves what the grid shows', async () => {
    await open();
    await press('عرض');
    await press('حذف');
    expect(state('عرض')).toBe('في الفئة');
    expect(text('.summary .sensitive')).toContain('الصلاحيات الحساسة: ١');
    expect(text('.summary .sensitive li')).toBe('فواتير البيع · حذف');
    expect(text('.save')).toBe('احفظ الفئة · صلاحيتين');
    await type('.name', ' مسؤول مشتريات ');
    find('.save').click();
    await settle();
    const call = backend.expectOne('/api/permission-categories');
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toEqual({ nameAr: 'مسؤول مشتريات', nameEn: null, description: null, permissionIds: [1, 3] });
    call.flush(ok({ id: 9 }));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/admin/permission-categories?id=9');
    expect(confirm.ask).not.toHaveBeenCalled();
  });

  it('copies the category in the URL and counts what was added to it', async () => {
    await open('?copy=2');
    expectSource(2, [1]);
    await settle();
    expect(radio('copy').checked).toBe(true);
    expect(find<HTMLSelectElement>('select').value).toBe('2');
    await press('إضافة');
    expect([state('عرض'), state('إضافة')]).toEqual(['في الفئة', 'هتتضاف']);
    expect(text('.parts')).toBe('١ من أمين مخزن١ زيادة');
  });

  it("doesn't copy what I don't hold, and says so", async () => {
    held.set(new Set(['Sales.Invoices.View']));
    await open('?copy=1');
    expectSource(1, [1, 3]);
    await settle();
    expect([state('عرض'), state('حذف')]).toEqual(['في الفئة', 'مش في الفئة']);
    expect(text('.not-copied')).toContain('صلاحيات مش معاك');
    await press('حذف');
    expect(state('حذف')).toBe('مش في الفئة');
  });

  it('keeps the grid when my permissions are read again (every session refresh)', async () => {
    await open('?copy=2');
    expectSource(2, [1]);
    await settle();
    await press('إضافة');
    held.set(everything());
    await settle();
    expect(state('إضافة')).toBe('هتتضاف');
  });

  it('asks before another start replaces what was picked', async () => {
    await open();
    await press('حذف');
    confirm.ask.mockResolvedValueOnce(false);
    radio('copy').click();
    await settle();
    expect(radio('empty').checked).toBe(true);
    expect(state('حذف')).toBe('في الفئة');
    confirm.ask.mockResolvedValueOnce(true);
    radio('copy').click();
    await settle();
    expectSource(1, [1, 2]);
    await settle();
    expect([state('عرض'), state('حذف')]).toEqual(['في الفئة', 'مش في الفئة']);
  });

  it('asks for the name, and says a taken one under its box', async () => {
    await open();
    expect(root().querySelector('.errt')).toBeNull();
    find('.save').click();
    await settle();
    expect(text('.errt')).toBe('اكتب اسم الفئة.');
    await type('.name', 'أمين مخزن');
    find('.save').click();
    await settle();
    backend
      .expectOne('/api/permission-categories')
      .flush({ isSuccess: false, statusCode: 409, code: 'Category.NameTaken', message: 'فيه فئة بنفس الاسم' }, { status: 409, statusText: 'x' });
    await settle();
    expect(text('.errt')).toBe('فيه فئة بنفس الاسم');
  });

  it('asks before leaving with something typed', async () => {
    await open();
    await type('.name', 'مسؤول');
    confirm.ask.mockResolvedValue(false);
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/admin/permission-categories');
    expect(router.url).toBe('/admin/permission-categories/new');
  });
});
