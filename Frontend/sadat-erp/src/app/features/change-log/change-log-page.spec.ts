import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { defaultFiltersGuard } from '../../shared/list/list-query';
import { ChangeLogItem } from './change-log.models';
import { ChangeLogPage } from './change-log-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const item = (id: number, more: Partial<ChangeLogItem> = {}): ChangeLogItem => ({
  id,
  occurredAt: '2026-10-17T07:20:00Z',
  userId: 'u-2',
  userName: 'منى عبد الله',
  area: 'Products',
  areaName: 'المنتجات',
  title: 'عدّل «نايل»',
  reference: 'نايل',
  changes: [{ field: 'SellingPrice', label: 'سعر البيع', old: '490', new: '520' }],
  note: null,
  link: { kind: 'Products', id: '12' },
  ...more,
});
const page = (items: readonly ChangeLogItem[], totalCount = items.length) => ({ items, page: 1, pageSize: 25, totalCount, totalPages: 1 });
const choices = {
  users: [
    { id: 'u-1', name: 'هشام عادل' },
    { id: 'system', name: 'السيستم' },
  ],
  areas: [{ code: 'Users', name: 'المستخدمين' }],
};

describe('ChangeLogPage (screen 78)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    held.add('Admin.ChangeLog.View');
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'admin/change-log', component: ChangeLogPage, canActivate: [defaultFiltersGuard(() => ({ from: '2026-12-06' }))] },
          { path: '**', children: [] },
        ]),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code) } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  const root = () => harness.routeNativeElement!.parentElement!;
  const all = (selector: string) => [...root().querySelectorAll<HTMLElement>(selector)];
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(items: readonly ChangeLogItem[], url = '/admin/change-log', expectedQuery = 'from=2026-12-06&page=1&pageSize=25'): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    backend.expectOne('/api/change-log/filters').flush(ok(choices));
    backend.expectOne(`/api/change-log?${expectedQuery}`).flush(ok(page(items)));
    await settle();
  }

  it('starts on the last 7 days when the URL has no filters', async () => {
    await open([item(1)]);
    expect(TestBed.inject(Router).url).toBe('/admin/change-log?from=2026-12-06');
    const [from] = all('sr-filter-dates .trigger');
    expect(text(from)).toContain('٦ ديسمبر ٢٠٢٦');
  });

  it('keeps the filters it was opened with', async () => {
    await open([], '/admin/change-log?userId=system&area=Users', 'userId=system&area=Users&page=1&pageSize=25');
    expect(all('.sr-filter').map(text)).toEqual(['المستخدم: السيستم', 'الشاشة: المستخدمين']);
    expect(text(root())).toContain('مفيش تغييرات بالفلاتر دي');
  });

  it('shows a line: who, the screen, the sentence, before ← after', async () => {
    await open([item(1)]);
    const row = all('tbody tr')[0];
    expect(text(row)).toContain('منى عبد الله');
    expect(text(row)).toContain('المنتجات');
    expect(text(row)).toContain('عدّل «نايل»');
    expect(text(row.querySelector('del')!)).toBe('490');
    expect(text(row.querySelector('ins')!)).toBe('520');
    expect(row.querySelector('.label')).toBeNull(); // one change: the title says which
  });

  it('shows two changes and «و N كمان» that opens the rest (D106)', async () => {
    const changes = ['Phone', 'Phone2', 'Address', 'InvoiceFooter'].map((field, index) => ({ field, label: field, old: `${index}`, new: `${index + 1}` }));
    await open([item(1, { changes, note: 'طلب المدير' })]);
    expect(all('.changes li').length).toBe(2);
    const more = root().querySelector<HTMLButtonElement>('.more')!;
    expect(text(more)).toBe('و٢ كمان');
    more.click();
    await settle();
    expect(all('.changes li').length).toBe(4);
    expect(root().querySelector('.more')).toBeNull();
    expect(text(root().querySelector('.note')!)).toBe('«طلب المدير»');
  });

  it('«افتح» only for a page that exists and the user may see', async () => {
    const lines = [
      item(1), // Products: no screen yet
      item(2, { link: { kind: 'ApplicationUser', id: 'u-9' } }),
      item(3, { link: { kind: 'Department', id: '4' } }),
      item(4, { link: null }), // deleted
      item(5, { link: { kind: 'ChartOfAccounts', id: '31' } }),
      item(6, { link: { kind: 'Supplier', id: '3' } }),
      item(7, { link: { kind: 'Plumber', id: '8' } }),
      item(8, { link: { kind: 'PurchaseInvoice', id: '40' } }),
    ];
    held.add('Admin.UserPermissions.View');
    held.add('Accounting.Accounts.View');
    held.add('Purchases.Suppliers.View');
    held.add('Loyalty.Plumbers.View');
    held.add('Purchases.Invoices.View');
    await open(lines);
    const opens = all('tbody tr').map((row) => row.querySelector('a')?.getAttribute('href') ?? null);
    expect(opens).toEqual([null, '/admin/users/u-9', null, null, '/accounts/chart?id=31', '/purchases/suppliers/3', '/loyalty/plumbers/8', '/purchases/invoices/40']);
  });

  it('a filter goes into the URL and back to page 1', async () => {
    await open([item(1)]);
    root().querySelector<HTMLButtonElement>('.sr-filter')!.click();
    await settle();
    [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')].find((b) => text(b) === 'السيستم')!.click();
    await settle();
    backend.expectOne('/api/change-log?userId=system&from=2026-12-06&page=1&pageSize=25').flush(ok(page([])));
    await settle();
  });

  it('shows the export only with its permission', async () => {
    await open([item(1)]);
    expect(root().querySelector('sr-export-button')).toBeNull();
  });
});
