import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { PermissionCatalog } from '../../core/permissions/permission-catalog';
import { unsavedChangesGuard } from '../../shared/forms/unsaved-changes';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { CategoriesPage } from './categories-page';
import { CategoryDetails, CategoryListItem } from './categories.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message = 'x') =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;
const permission = (id: number, code: string) => ({ id, code, action: code.split('.')[2], isSensitive: false, isBaseline: false });

const catalog: PermissionCatalog = {
  actions: ['View', 'Create', 'Delete'],
  modules: [
    {
      code: 'Sales',
      name: 'المبيعات',
      screens: [
        { code: 'Sales.Invoices', name: 'فواتير البيع', permissions: ['View', 'Create', 'Delete'].map((action, i) => permission(i + 1, `Sales.Invoices.${action}`)) },
      ],
    },
  ],
};

const row = (id: number, name: string, userCount: number, more: Partial<CategoryListItem> = {}): CategoryListItem => ({
  id,
  name,
  description: null,
  userCount,
  permissionCount: 2,
  forNewAccounts: false,
  ...more,
});
const list = [row(1, 'محاسب مبيعات', 7, { description: 'بيعمل الفواتير' }), row(2, 'أمين مخزن', 0, { permissionCount: 0 }), row(4, 'موظف', 0, { forNewAccounts: true })];
const details: CategoryDetails = {
  id: 1,
  nameAr: 'محاسب مبيعات',
  nameEn: 'Sales accountant',
  description: 'بيعمل الفواتير',
  permissionIds: [1, 2],
  userCount: 7,
  editable: [1, 2, 3],
  rowVersion: 'v1',
};

describe('CategoriesPage (screen 12)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };

  beforeEach(() => {
    localStorage.clear();
    held.clear();
    ['View', 'Create', 'Update', 'Delete'].forEach((action) => held.add(`Admin.PermissionCategories.${action}`));
    confirm.ask.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [{ path: 'admin/permission-categories', component: CategoriesPage, canDeactivate: [unsavedChangesGuard], runGuardsAndResolvers: 'paramsOrQueryParamsChange' }],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code), reloadAccess: () => of(undefined) } },
        { provide: ConfirmService, useValue: confirm },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
    localStorage.clear();
  });

  const root = () => harness.routeNativeElement!.parentElement!;
  const find = <T extends HTMLElement>(selector: string) => root().querySelector<T>(selector)!;
  const text = (selector: string) => find(selector).textContent!.replace(/\s+/g, ' ').trim();
  const cell = (action: string) => find<HTMLButtonElement>(`.cell[aria-label^="فواتير البيع · ${action}"]`);
  const state = (action: string) => cell(action).getAttribute('aria-label')!.split(': ')[1];
  const expectList = (data: unknown = list) => backend.expectOne('/api/permission-categories').flush(ok(data));
  const expectDetails = (data: CategoryDetails = details) => backend.expectOne(`/api/permission-categories/${data.id}`).flush(ok(data));

  // Not `whenStable`: what is still being read keeps the page unstable until it is flushed.
  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(data: CategoryDetails = details, query = ''): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/permission-categories' + query);
    backend.expectOne('/api/permission-catalog').flush(ok(catalog));
    expectList();
    await settle();
    expectDetails(data);
    await settle();
  }

  async function press(action: string): Promise<void> {
    cell(action).click();
    await settle();
  }

  /** The «⋯» menu, opened: each action's text. */
  async function menu(): Promise<HTMLButtonElement[]> {
    find('.dots').click();
    await settle();
    return [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')];
  }

  it('lists the categories and shows the first one', async () => {
    await open();
    const links = [...root().querySelectorAll('.list a')].map((a) => a.textContent!.replace(/\s+/g, ' ').trim());
    expect(links[0]).toBe('محاسب مبيعات٧ مستخدمين · صلاحيتين');
    expect(links[1]).toBe('أمين مخزنمفيش مستخدمين · الأساسية بس');
    expect(find('.list a').getAttribute('aria-current')).toBe('page');
    expect(text('h2')).toBe('محاسب مبيعات');
    expect([state('عرض'), state('حذف')]).toEqual(['في الفئة', 'مش في الفئة']);
    expect(root().querySelector('.bar p')).toBeNull();
  });

  it('opens the category in the URL', async () => {
    await open({ ...details, id: 2, permissionIds: [] }, '?id=2');
    expect(text('h2')).toBe('أمين مخزن');
  });

  it('says what saving will change and for how many, then saves over the version it read', async () => {
    await open();
    await press('عرض');
    await press('حذف');
    expect(text('.bar p')).toBe('هتضيف صلاحية واحدة وتشيل صلاحية واحدة — ده هيأثر على ٧ مستخدمين، وكل واحد هيوصله إشعار.');
    find('.save').click();
    const call = backend.expectOne('/api/permission-categories/1');
    expect(call.request.method).toBe('PUT');
    expect(call.request.body).toEqual({
      nameAr: 'محاسب مبيعات',
      nameEn: 'Sales accountant',
      description: 'بيعمل الفواتير',
      permissionIds: [2, 3],
      rowVersion: 'v1',
    });
    call.flush(ok({ id: 1 }));
    await settle();
    expectList();
    expectDetails({ ...details, permissionIds: [2, 3], rowVersion: 'v2' });
    await settle();
    expect([state('عرض'), state('حذف')]).toEqual(['مش في الفئة', 'في الفئة']);
    expect(root().querySelector('.save')).toBeNull();
  });

  it('picks the whole group, and takes it all back', async () => {
    await open();
    find('.whole').click();
    await settle();
    expect(state('حذف')).toBe('هتتضاف');
    [...root().querySelectorAll('button')].find((b) => b.textContent!.includes('تراجع'))!.click();
    await settle();
    expect(state('حذف')).toBe('مش في الفئة');
  });

  it('after someone else saved, offers the new version', async () => {
    await open();
    await press('حذف');
    confirm.ask.mockResolvedValue(true);
    find('.save').click();
    backend.expectOne('/api/permission-categories/1').flush(...refusal(409, 'Common.ConcurrencyConflict'));
    await settle();
    expect(confirm.ask).toHaveBeenCalledOnce();
    expectList();
    expectDetails({ ...details, permissionIds: [1], rowVersion: 'v2' });
    await settle();
    expect([state('إضافة'), state('حذف')]).toEqual(['مش في الفئة', 'مش في الفئة']);
  });

  it('asks before going to another category with changes not saved', async () => {
    await open();
    await press('حذف');
    const router = TestBed.inject(Router);
    confirm.ask.mockResolvedValueOnce(false);
    await router.navigateByUrl('/admin/permission-categories?id=2');
    await settle();
    expect(text('h2')).toBe('محاسب مبيعات');
    confirm.ask.mockResolvedValueOnce(true);
    await router.navigateByUrl('/admin/permission-categories?id=2');
    await settle();
    expectDetails({ ...details, id: 2, permissionIds: [], userCount: 0 });
    await settle();
    expect(text('h2')).toBe('أمين مخزن');
    await press('عرض');
    expect(text('.bar p')).toBe('هتضيف صلاحية واحدة — مفيش حد عليها دلوقتي.');
  });

  it('is read only when it holds what I do not, or is my own', async () => {
    await open({ ...details, editable: [] });
    expect(text('.read-only')).toContain('صلاحيات مش معاك');
    await press('حذف');
    expect(state('حذف')).toBe('مش في الفئة');
    expect((await menu())[0].textContent).toContain('صلاحيات مش معاك');
  });

  it('says so when it is my own', async () => {
    held.add('Sales.Invoices.View').add('Sales.Invoices.Create');
    await open({ ...details, editable: [] });
    expect(text('.read-only')).toContain('الفئة اللي إنت عليها');
  });

  it('only shows what I may do', async () => {
    held.clear();
    await open({ ...details, editable: [1, 2, 3] });
    expect(root().querySelector('.dots')).toBeNull();
    expect(text('sr-page-header')).not.toContain('فئة جديدة');
    expect(cell('عرض').title).toBe('معاك صلاحية العرض بس');
    expect(root().querySelector('.read-only')).toBeNull();
  });

  describe('delete (D92)', () => {
    const remove = async () => (await menu()).find((item) => item.textContent!.includes('امسح الفئة'))!;

    it('is locked while users are on it', async () => {
      await open();
      const item = await remove();
      expect(item.textContent).toContain('عليها ٧ مستخدمين. انقل اللي عليها لفئة تانية الأول.');
      expect(item.getAttribute('aria-disabled')).toBe('true');
    });

    it('is locked when new accounts start in it', async () => {
      await open({ ...details, id: 4, userCount: 0 }, '?id=4');
      expect((await remove()).textContent).toContain('الحسابات الجديدة بتبدأ بيها');
    });

    it('asks, deletes, and goes back to the first', async () => {
      await open({ ...details, id: 2, userCount: 0 }, '?id=2');
      confirm.ask.mockResolvedValue(true);
      (await remove()).click();
      await settle();
      const call = backend.expectOne('/api/permission-categories/2');
      expect(call.request.method).toBe('DELETE');
      call.flush(ok({ id: 2 }));
      await settle();
      expectDetails();
      expectList([list[0], list[2]]);
      await settle();
      expect(TestBed.inject(Router).url).toBe('/admin/permission-categories');
      expect(text('h2')).toBe('محاسب مبيعات');
    });
  });

  it('renames it with its permissions as they were, and says a taken name under its box (D92, D93)', async () => {
    await open();
    (await menu())[0].click();
    await settle();
    const modal = document.querySelector<HTMLElement>('sr-category-names-modal')!;
    const [name, english] = [...modal.querySelectorAll('input')];
    expect(english.value).toBe('Sales accountant');
    name.value = ' أمين مخزن ';
    name.dispatchEvent(new Event('input'));
    english.value = '';
    english.dispatchEvent(new Event('input'));
    const submit = async () => {
      modal.querySelector<HTMLButtonElement>('[type=submit]')!.click();
      await settle();
      return backend.expectOne('/api/permission-categories/1');
    };
    (await submit()).flush(...refusal(409, 'Category.NameTaken', 'فيه فئة بنفس الاسم'));
    await settle();
    expect(modal.querySelector('.errt')!.textContent).toBe('فيه فئة بنفس الاسم');
    name.value = 'محاسب';
    name.dispatchEvent(new Event('input'));
    const call = await submit();
    expect(call.request.body).toEqual({ nameAr: 'محاسب', nameEn: null, description: 'بيعمل الفواتير', permissionIds: [1, 2], rowVersion: 'v1' });
    call.flush(ok({ id: 1 }));
    await settle();
    expectList([row(1, 'محاسب', 7)]);
    expectDetails({ ...details, nameAr: 'محاسب' });
    await settle();
    expect(text('h2')).toBe('محاسب');
  });
});
