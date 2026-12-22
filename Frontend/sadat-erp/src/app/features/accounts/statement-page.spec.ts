import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { AccountStatement } from './accounts.models';
import { StatementPage } from './statement-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const statement = (isLeaf: boolean): AccountStatement => ({
  account: { id: 31, code: '1.1.4', name: 'عهد المناديب', nature: 'Debit', isLeaf },
  from: '2026-10-01',
  to: '2026-10-19',
  openingBalance: 61000,
  totalDebit: 42000,
  totalCredit: 30000,
  closingBalance: 73000,
  lines: {
    items: [
      {
        entryId: 88,
        entryNumber: 'JE-0088',
        entryDate: '2026-10-03',
        accountCode: '1.1.4.1',
        accountName: 'كريم سامي',
        description: 'صرف كاش لسبّاك',
        sourceType: 'Custody',
        sourceName: 'عهدة',
        link: { kind: 'Custody', id: '214' },
        debit: 3600,
        credit: 0,
        balance: 64600,
      },
    ],
    page: 1,
    pageSize: 25,
    totalCount: 1,
    totalPages: 1,
  },
});

describe('StatementPage («عرض الحركة», D120)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    held.add('Accounting.Accounts.View');
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'accounts/statement/:id', component: StatementPage }, { path: '**', children: [] }], withComponentInputBinding()),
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
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(url: string, query: string, answer: AccountStatement): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne(`/api/accounts/31/statement?${query}`).flush(ok(answer));
    await settle();
  }

  it('shows the four totals and the lines; a parent names each line’s account', async () => {
    await open('/accounts/statement/31', 'page=1&pageSize=25', statement(false));
    expect(text(root().querySelector('h1')!)).toBe('كشف حساب عهد المناديب');
    expect(all('sr-kpi').map(text)).toEqual([
      expect.stringContaining('٦١٬٠٠٠'),
      expect.stringContaining('٤٢٬٠٠٠'),
      expect.stringContaining('٣٠٬٠٠٠'),
      expect.stringContaining('٧٣٬٠٠٠'),
    ]);
    expect(text(root())).toContain('بكل الحسابات اللي تحته');
    expect(text(root())).toContain('كريم سامي');
    expect(root().querySelector('a.number')!.getAttribute('href')).toBe('/accounts/journal/88');
    expect(root().querySelector<HTMLInputElement>('sr-combobox input')!.value).toBe('1.1.4 عهد المناديب');
  });

  it('a leaf has no account column; the dates in the URL are sent; export only with its permission', async () => {
    await open('/accounts/statement/31?from=2026-10-01&to=2026-10-19', 'from=2026-10-01&to=2026-10-19&page=1&pageSize=25', statement(true));
    expect(text(root())).not.toContain('كريم سامي');
    expect(text(root())).not.toContain('تصدير');
    expect(text(root())).toContain('اطبع A4');
  });

  it('starts at the month of «لحد» when «من» is cleared', async () => {
    await open('/accounts/statement/31?to=2026-09-30', 'from=2026-09-01&to=2026-09-30&page=1&pageSize=25', statement(true));
  });

  it('a page change keeps the dates', async () => {
    await open('/accounts/statement/31?from=2026-10-01', 'from=2026-10-01&page=1&pageSize=25', statement(true));
    await TestBed.inject(Router).navigateByUrl('/accounts/statement/31?from=2026-10-01&page=2');
    await settle();
    backend.expectOne('/api/accounts/31/statement?from=2026-10-01&page=2&pageSize=25').flush(ok(statement(true)));
    await settle();
  });
});
