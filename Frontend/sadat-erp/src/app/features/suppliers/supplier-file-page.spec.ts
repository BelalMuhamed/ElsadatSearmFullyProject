import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { SupplierFilePage } from './supplier-file-page';
import { SupplierDetails } from './suppliers.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });

const supplier: SupplierDetails = {
  id: 3,
  name: 'مصنع الشرق للخلاطات',
  phone: '01001122334',
  governorateId: 5,
  governorateName: 'الشرقية',
  cityId: 41,
  cityName: 'العاشر من رمضان',
  address: null,
  balance: 214800,
  isActive: true,
  createdAt: '2026-12-20T08:12:00Z',
  createdBy: 'هشام فؤاد',
};
const statement = {
  account: { id: 70, code: '2.1.1.1', name: supplier.name, nature: 'Credit', isLeaf: true },
  from: '2026-10-01',
  to: '2026-10-18',
  openingBalance: 126400,
  totalDebit: 0,
  totalCredit: 88400,
  closingBalance: 214800,
  lines: {
    items: [
      { entryId: 12, entryNumber: 'JE-0012', entryDate: '2026-10-07', accountCode: '2.1.1.1', accountName: 'x', description: 'فاتورة شراء PUR-0216', sourceType: 'PurchaseInvoice', sourceName: 'فاتورة شراء', link: null, debit: 0, credit: 88400, balance: 214800 },
    ],
    page: 1,
    pageSize: 25,
    totalCount: 1,
    totalPages: 1,
  },
};

describe('SupplierFilePage (screen 29)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    ['Purchases.Suppliers.View', 'Purchases.Suppliers.ViewBalance', 'Accounting.JournalEntries.View'].forEach((code) => held.add(code));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'purchases/suppliers/:id', component: SupplierFilePage }, { path: '**', children: [] }], withComponentInputBinding()),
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

  const statementCall = () => backend.expectOne((request) => request.url === '/api/suppliers/3/statement');

  async function open(url: string, answer: SupplierDetails = supplier): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    backend.expectOne('/api/suppliers/3').flush(ok(answer));
    await settle();
  }

  it('opens on the statement, with what we owe in the head', async () => {
    await open('/purchases/suppliers/3');
    statementCall().flush(ok(statement));
    await settle();
    expect(text(root().querySelector('.figure')!)).toBe('علينا ليه٢١٤٬٨٠٠ ج.م');
    expect(text(root().querySelector('tbody')!)).toContain('رصيد أول المدة');
    expect(root().querySelector('tbody a')!.getAttribute('href')).toBe('/accounts/journal/12');
  });

  it('a supplier who owes us says so without a minus; the details tab keeps the days', async () => {
    await open('/purchases/suppliers/3?from=2026-10-01&page=2', { ...supplier, balance: -3400 });
    statementCall().flush(ok(statement));
    await settle();
    expect(text(root().querySelector('.figure')!)).toBe('لينا عنده٣٬٤٠٠ ج.م');
    all('[role=tab]').find((tab) => text(tab) === 'البيانات')!.click();
    await settle();
    expect(TestBed.inject(Router).url).toBe('/purchases/suppliers/3?from=2026-10-01&tab=details');
    expect(text(root().querySelector('dl')!)).toContain('هشام فؤاد');
  });

  it('without the balance permission it opens on the details with no money, even from the statement’s link', async () => {
    held.delete('Purchases.Suppliers.ViewBalance');
    await open('/purchases/suppliers/3?tab=statement', { ...supplier, balance: null });
    expect(all('[role=tab]').map(text)).toEqual(['البيانات']);
    expect(root().querySelector('.figure')).toBeNull();
  });

  it('an inactive supplier is said so, and only who may brings them back', async () => {
    held.add('Purchases.Suppliers.Deactivate');
    await open('/purchases/suppliers/3?tab=details', { ...supplier, isActive: false });
    expect(text(root())).toContain('المورد موقوف');
    expect(all('.actions button').map(text)).toEqual(['رجّع المورد']);
  });

  it('an address that is not a supplier’s says so without asking the server', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/purchases/suppliers/abc');
    await settle();
    expect(text(root())).toContain('المورد ده مش موجود.');
  });
});
