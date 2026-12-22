import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { CustomerFilePage } from './customer-file-page';
import { CustomerDetails } from './customers.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const customer: CustomerDetails = {
  id: 7,
  name: 'الحاج سيد عبد الرحمن',
  type: 'Merchant',
  phone: '01001234567',
  governorateId: 5,
  governorateName: 'المنوفية',
  cityId: 41,
  cityName: 'السادات',
  address: null,
  discounts: [
    { order: 1, special: 5, effective: 5 },
    { order: 2, special: null, effective: 3 },
    { order: 3, special: 0, effective: 0 },
  ],
  balance: 64200,
  points: 1860,
  status: 'Active',
  suspendedReason: null,
  lastLoginAt: null,
  createdAt: '2026-12-20T08:12:00Z',
  createdBy: 'هشام فؤاد',
};
const statement = (page = 1) => ({
  account: { id: 90, code: '1.1.3.1', name: customer.name, nature: 'Debit', isLeaf: true },
  from: '2026-10-01',
  to: '2026-10-18',
  openingBalance: 58300,
  totalDebit: 32400,
  totalCredit: 26500,
  closingBalance: 64200,
  lines: {
    items: [
      { entryId: 12, entryNumber: 'JE-0012', entryDate: '2026-10-03', accountCode: '1.1.3.1', accountName: 'x', description: 'فاتورة بيع INV-1012', sourceType: 'SalesInvoice', sourceName: 'فاتورة بيع', link: { kind: 'SalesInvoice', id: '1012' }, debit: 32400, credit: 0, balance: 90700 },
      { entryId: 13, entryNumber: 'JE-0013', entryDate: '2026-10-06', accountCode: '1.1.3.1', accountName: 'x', description: 'سند قبض', sourceType: 'Receipt', sourceName: 'سند قبض', link: { kind: 'Receipt', id: '331' }, debit: 0, credit: 26500, balance: 64200 },
    ],
    page,
    pageSize: 25,
    totalCount: 2,
    totalPages: 1,
  },
});
const points = {
  points: 1860,
  fromInvoices: 783,
  entries: {
    items: [
      { id: 3, date: '2026-10-18T10:05:00Z', reason: 'InvoiceConfirmed', reasonName: 'فاتورة بيع', sourceNumber: 'INV-1039', link: null, counterpartName: null, note: null, points: 221, status: 'Posted', balanceAfter: 1860 },
      { id: 2, date: '2026-10-10T10:05:00Z', reason: 'InvoiceCancelled', reasonName: 'إلغاء فاتورة', sourceNumber: 'INV-1020', link: null, counterpartName: null, note: null, points: -40, status: 'Posted', balanceAfter: 1639 },
    ],
    page: 1,
    pageSize: 25,
    totalCount: 2,
    totalPages: 1,
  },
};

describe('CustomerFilePage (screen 27)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    ['Sales.Customers.View', 'Sales.Customers.ViewBalance', 'Accounting.JournalEntries.View'].forEach((code) => held.add(code));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'sales/customers/:id', component: CustomerFilePage }, { path: '**', children: [] }], withComponentInputBinding()),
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

  /** The month card's call asks for one row; the tab's for a page. */
  const pointsCall = (pageSize: string): TestRequest =>
    backend.expectOne((request) => request.url === '/api/customers/7/points' && request.params.get('pageSize') === pageSize);
  const statementCall = () => backend.expectOne((request) => request.url === '/api/customers/7/statement');

  async function open(url: string, answer: CustomerDetails = customer): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne('/api/customers/7').flush(ok(answer));
    await settle();
    pointsCall('1').flush(ok(points));
  }

  it('opens on the statement: the opening balance first, each entry linked, the period’s totals last', async () => {
    await open('/sales/customers/7');
    statementCall().flush(ok(statement()));
    await settle();
    expect(text(root().querySelector('.head')!)).toContain('خصمه ٥٪ + ٣٪');
    expect(text(root().querySelector('.head')!)).toContain('عليه ٦٤٬٢٠٠');
    expect(text(root().querySelector('.columns > .side')!)).toContain('+٧٨٣');
    const rows = all('tbody tr').map(text);
    expect(rows[0]).toContain('رصيد أول المدة');
    expect(rows[0]).toContain('٥٨٬٣٠٠');
    expect(all('tbody a').map((link) => link.getAttribute('href'))).toEqual(['/accounts/journal/12', '/accounts/journal/13']);
    expect(text(root().querySelector('tfoot')!)).toMatch(/إجمالي الفترة.*٣٢٬٤٠٠.*٢٦٬٥٠٠.*٦٤٬٢٠٠/);
  });

  it('page 2 has no opening row, and the numbers have no link without the journal permission', async () => {
    held.delete('Accounting.JournalEntries.View');
    await open('/sales/customers/7?page=2');
    statementCall().flush(ok(statement(2)));
    await settle();
    expect(text(root().querySelector('tbody')!)).not.toContain('رصيد أول المدة');
    expect(all('tbody a')).toHaveLength(0);
  });

  it('the points tab keeps the days and shows what each entry added or took', async () => {
    await open('/sales/customers/7?from=2026-10-01&to=2026-10-18&page=2');
    statementCall().flush(ok(statement(2)));
    await settle();
    all('[role=tab]').find((tab) => text(tab) === 'حركة النقاط')!.click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/sales/customers/7?from=2026-10-01&to=2026-10-18&tab=points');
    const call = pointsCall('25');
    expect([call.request.params.get('from'), call.request.params.get('to')]).toEqual(['2026-10-01', '2026-10-18']);
    call.flush(ok(points));
    await settle();
    expect(all('tbody b').map(text)).toEqual(['+٢٢١', '−٤٠']);
  });

  it('starts the statement at the month of «لحد» when «من» is cleared', async () => {
    await open('/sales/customers/7?to=2026-09-30');
    const call = statementCall();
    expect(call.request.params.get('from')).toBe('2026-09-01');
    expect(call.request.params.get('to')).toBe('2026-09-30');
    call.flush(ok(statement()));
    await settle();
  });

  it('without the balance permission there is no money and no statement, even from its link', async () => {
    held.delete('Sales.Customers.ViewBalance');
    await open('/sales/customers/7?tab=statement', { ...customer, balance: null });
    pointsCall('25').flush(ok(points));
    await settle();
    expect(all('[role=tab]').map(text)).toEqual(['حركة النقاط', 'البيانات']);
    expect(text(root())).not.toContain('الرصيد المالي');
  });

  it('the details say which discounts are the customer’s own, and why they are suspended', async () => {
    held.add('Sales.Customers.Deactivate');
    await open('/sales/customers/7?tab=details', { ...customer, status: 'Suspended', suspendedReason: 'بطّل يدفع' });
    await settle();
    expect(all('dl ol li').map(text)).toEqual(['٥٪ خاص بيه', '٣٪ من الخصم العام', '٠٪ خاص بيه']);
    expect(text(root())).toContain('لسه مدخلش');
    expect(text(root())).toContain('السبب: بطّل يدفع');
    expect(all('.actions button').map(text)).toEqual(['رجّع العميل']);
  });

  it('an address that is not a customer’s says so without asking the server', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/sales/customers/abc');
    await settle();
    expect(text(root())).toContain('العميل ده مش موجود.');
  });
});
