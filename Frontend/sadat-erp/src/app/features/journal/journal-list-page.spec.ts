import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { JournalListPage } from './journal-list-page';
import { JournalEntryRow } from './journal.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const row = (id: number, more: Partial<JournalEntryRow> = {}): JournalEntryRow => ({
  id,
  entryNumber: `JE-00${id}`,
  entryDate: '2026-10-19',
  status: 'Posted',
  source: 'Manual',
  sourceName: 'يدوي',
  manualType: 'OperatingExpenses',
  manualTypeName: 'مصروفات تشغيل',
  description: 'مصاريف شحن',
  referenceNo: 'BILL-7712',
  total: 5040,
  isBalanced: true,
  createdByName: 'منى عبد الله',
  postedByName: 'هشام عادل',
  postedAt: '2026-10-19T09:00:00Z',
  reversedBy: null,
  reversalOf: null,
  link: null,
  ...more,
});
const page = (items: readonly JournalEntryRow[]) => ({ items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 });

describe('JournalListPage (D108)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    held.add('Accounting.JournalEntries.View');
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'accounts/journal', component: JournalListPage },
          { path: '**', children: [] },
        ]),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code) } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  const root = () => harness.routeNativeElement!.parentElement!;
  const all = (selector: string) => [...root().querySelectorAll<HTMLElement>(selector)];
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(url: string, query: string, items: readonly JournalEntryRow[]): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    backend.expectOne(`/api/journal-entries?${query}`).flush(ok(page(items)));
    await settle();
  }

  it('reads the filters from the URL; a draft says so, and whether it balances', async () => {
    await open('/accounts/journal?from=2026-10-01&status=Draft', 'from=2026-10-01&status=Draft&page=1&pageSize=25', [
      row(92, { entryNumber: null, status: 'Draft', isBalanced: false }),
      row(40, { reversedBy: { id: 95, entryNumber: 'JE-0095' } }),
    ]);
    const numbers = all('a.number');
    expect(numbers.map(text)).toEqual(['مسودة', 'JE-0040']);
    expect(numbers[0].getAttribute('href')).toBe('/accounts/journal/92');
    const chips = all('.chips').map(text);
    expect(all('.chips')[0].querySelectorAll('sr-chip').length).toBe(2);
    expect(chips[0]).toContain('غير متوازن');
    expect(chips[1]).toBe('اتعكس');
    expect(text(root())).toContain('يدوي · مصروفات تشغيل');
  });

  it('«+ قيد جديد» and the export only with their permissions', async () => {
    await open('/accounts/journal', 'page=1&pageSize=25', []);
    expect(text(root())).not.toContain('+ قيد جديد');
    expect(text(root())).not.toContain('تصدير');
  });

  it('with them, both are there', async () => {
    held.add('Accounting.JournalEntries.Create');
    held.add('Accounting.JournalEntries.Export');
    await open('/accounts/journal', 'page=1&pageSize=25', []);
    expect(text(root())).toContain('+ قيد جديد');
    expect(text(root())).toContain('تصدير Excel / PDF');
  });

  it('an account in the URL shows its code and name in the account filter', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/accounts/journal?accountId=7');
    backend.expectOne('/api/journal-entries?accountId=7&page=1&pageSize=25').flush(ok(page([])));
    backend
      .expectOne((request) => request.url === '/api/lookups/accounts' && request.params.get('includeId') === '7')
      .flush(ok([{ id: 7, code: '1.1.1.1', name: 'الخزنة الرئيسية', kind: 'Cash', isPostable: true }]));
    await settle();
    expect(root().querySelector<HTMLInputElement>('sr-combobox input')!.value).toBe('1.1.1.1 الخزنة الرئيسية');
  });
});
