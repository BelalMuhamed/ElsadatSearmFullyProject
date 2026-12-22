import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { SupplierBalancesPage } from './supplier-balances-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const base = '/api/suppliers/opening-balances/import';

describe('SupplierBalancesPage (screen 74)', () => {
  let backend: HttpTestingController;
  let fixture: ComponentFixture<SupplierBalancesPage>;
  let canSeeBalance = true;

  beforeEach(() => {
    canSeeBalance = true;
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: () => canSeeBalance } },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  const root = () => fixture.nativeElement as HTMLElement;
  const text = () => root().textContent!.replace(/\s+/g, ' ');

  async function settle(): Promise<void> {
    await new Promise((done) => setTimeout(done));
    await fixture.whenStable();
  }

  it('shows the totals before confirming, then the entry’s number', async () => {
    fixture = TestBed.createComponent(SupplierBalancesPage);
    await settle();
    expect(root().querySelector('.sr-kpis')).toBeNull();

    const picker = root().querySelector<HTMLInputElement>('input[type=file]')!;
    const file = new File(['x'], 'balances.xlsx');
    Object.defineProperty(picker, 'files', { value: [file] });
    picker.dispatchEvent(new Event('change'));
    await settle();
    backend.expectOne(`${base}/preview`).flush(
      ok({
        fileName: 'balances.xlsx',
        columns: [{ key: 'phone', header: 'الموبايل', required: true }],
        rows: [{ row: 2, values: { phone: '01001234567' }, errors: [] }],
        validCount: 1,
        invalidCount: 0,
        totalOwes: 3400,
        totalCredit: 64200,
        totalPoints: 0,
      }),
    );
    await settle();
    expect(root().querySelector('.sr-kpis')!.textContent!.replace(/\s+/g, ' ')).toMatch(/علينا ليهم.*٦٤٬٢٠٠.*لينا عندهم.*٣٬٤٠٠/);

    root().querySelector<HTMLButtonElement>('sr-import-review .actions > button')!.click();
    await settle();
    backend.expectOne(base).flush(ok({ added: 1, skipped: [], journalEntryNumber: 'JE-0009' }));
    await settle();
    expect(text()).toContain('اتسجلت الأرصدة بالقيد JE-0009.');
    expect(root().querySelector('.sr-kpis')).toBeNull();
  });

  it('is refused without the balance permission', async () => {
    canSeeBalance = false;
    fixture = TestBed.createComponent(SupplierBalancesPage);
    await settle();
    expect(root().querySelector('sr-import-flow')).toBeNull();
  });
});
