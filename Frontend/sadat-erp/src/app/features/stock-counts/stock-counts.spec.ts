import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { saveBeforeLeavingGuard } from '../../shared/forms/unsaved-changes';
import { merge, rowOf, totalsOf, valueOf } from './count-sheet';
import { StockCountPage } from './stock-count-page';
import { StockCountLine } from './stock-counts.models';
import { StockCountsPage } from './stock-counts-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const line = (productId: number, name: string, bookQuantity: number, countedQuantity: number | null = null, more = {}): StockCountLine => ({
  productId,
  code: `P-${productId}`,
  name,
  bookQuantity,
  countedQuantity,
  unitCost: 10,
  note: null,
  ...more,
});
const sheet = (lines: readonly StockCountLine[], more = {}) => ({
  id: 13,
  number: 'CNT-0013',
  warehouseId: 2,
  warehouseName: 'القاهرة',
  status: 'InProgress',
  startedAt: '2026-12-19T09:00:00Z',
  startedBy: 'عمرو جلال',
  approvedAt: null,
  approvedBy: null,
  cancelledAt: null,
  cancelledBy: null,
  cancelReason: null,
  journalEntryId: null,
  journalEntryNumber: null,
  canCount: true,
  lines,
  ...more,
});
const twoLines = [line(1, 'خلاط', 20), line(2, 'سيفون', 6)];

describe('count-sheet', () => {
  it('values a difference like the server: half away from zero, and no binary dust', () => {
    const row = rowOf(line(1, 'خلاط', 0.3, 0.1, { unitCost: 10.025 }), 'en');
    expect(valueOf(row)).toBe(-2.01); // −0.2 × 10.025 = −2.005
    const totals = totalsOf([row, rowOf(line(2, 'سيفون', 5, 7), 'en'), rowOf(line(3, 'حوض', 4, 4), 'en'), rowOf(line(4, 'بانيو', 1), 'en')]);
    expect(totals).toMatchObject({ counted: 3, matching: 1, shortItems: 1, shortQuantity: 0.2, overItems: 1, overQuantity: 2, netValue: 17.99 });
  });

  it('keeps what is typed and not saved, and takes the rest from the server', () => {
    const rows = twoLines.map((item) => rowOf(item, 'en'));
    const typed = [{ ...rows[0], text: '18' }, rows[1]];
    const merged = merge(typed, [line(1, 'خلاط', 20), line(2, 'سيفون', 6, 5), line(3, 'حوض', 0)], null, 'en');
    expect(merged.map(({ text }) => text)).toEqual(['18', '5', '']);
  });
});

describe('Stock counts (screen 34)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();

  beforeEach(() => {
    held.clear();
    ['StockCounts.View', 'StockCounts.Create', 'StockCounts.Approve', 'Stock.ViewCost'].forEach((code) => held.add(`Inventory.${code}`));
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'stores/count', component: StockCountsPage },
            { path: 'stores/count/:id', component: StockCountPage, canDeactivate: [saveBeforeLeavingGuard] },
            { path: '**', children: [] },
          ],
          withComponentInputBinding(),
        ),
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
  const text = (element: Element | null) => element!.textContent!.replace(/\s+/g, ' ').trim();
  const box = (productId: number) => root().querySelector<HTMLInputElement>(`input[data-counted="${productId}"]`)!;
  const button = (label: string, within: ParentNode = root()) => [...within.querySelectorAll('button')].find((item) => text(item) === label);
  const dialog = () => document.querySelector<HTMLElement>('sr-confirm-modal')!;

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(count: unknown): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/stores/count/13');
    await settle();
    backend.expectOne('/api/stock-counts/13').flush(ok(count));
    await settle();
  }

  async function write(input: HTMLInputElement, value: string, leave = true): Promise<void> {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    if (leave) {
      input.dispatchEvent(new Event('blur'));
    }
    await settle();
  }

  const saveDelay = () => new Promise((done) => setTimeout(done, 1100));

  it('counts the differences while typing and saves the changed lines together (D152)', async () => {
    await open(sheet(twoLines));
    expect(text(root().querySelector('sr-chip'))).toBe('جاري · ٠ من ٢ اتعدّوا');
    await write(box(1), '١٨');
    await write(box(2), '7');
    expect(text(root().querySelector('.sr-kpis'))).toContain('صنف واحد · قطعتين');
    expect(text(root().querySelector('.saved'))).toBe('لسه متحفظش');
    await saveDelay();
    await settle();
    const call = backend.expectOne('/api/stock-counts/13/lines');
    expect(call.request.body).toEqual({
      lines: [
        { productId: 1, countedQuantity: 18, note: null },
        { productId: 2, countedQuantity: 7, note: null },
      ],
    });
    call.flush(ok(sheet([line(1, 'خلاط', 20, 18), line(2, 'سيفون', 6, 7)])));
    await settle();
    expect(text(root().querySelector('.saved'))).toBe('✓ كله محفوظ');
  });

  it('never saves a wrong quantity, and says it under the box', async () => {
    await open(sheet(twoLines));
    await write(box(1), '1.2345');
    expect(text(root().querySelector('.wrong'))).toContain('٣ أرقام');
    await saveDelay();
    backend.expectNone('/api/stock-counts/13/lines');
    expect(text(root().querySelector('.why'))).toContain('مكتوبة غلط');
    await write(box(1), ''); // nothing left to ask about
  });

  it('keeps what was typed when saving fails, and tries again', async () => {
    await open(sheet(twoLines));
    await write(box(1), '18');
    await saveDelay();
    backend.expectOne('/api/stock-counts/13/lines').flush(...refusal(500, 'Server', 'حصلت مشكلة'));
    await settle();
    expect(text(root().querySelector('.saved'))).toContain('متحفظش: حصلت مشكلة');
    expect(box(1).value).toBe('18');
    button('حاول تاني')!.click();
    await settle();
    backend.expectOne('/api/stock-counts/13/lines').flush(ok(sheet([line(1, 'خلاط', 20, 18), twoLines[1]])));
    await settle();
    expect(text(root().querySelector('.saved'))).toBe('✓ كله محفوظ');
  });

  it('saves what is left on the way out, without asking', async () => {
    await open(sheet(twoLines));
    await write(box(1), '18', false);
    const leaving = TestBed.inject(Router).navigateByUrl('/elsewhere');
    await settle();
    backend.expectOne('/api/stock-counts/13/lines').flush(ok(sheet([line(1, 'خلاط', 20, 18), twoLines[1]])));
    expect(await leaving).toBe(true);
    expect(dialog()).toBeNull();
  });

  it('approves once every line is counted, after saying what changes', async () => {
    const counted = [line(1, 'خلاط', 20, 18), line(2, 'سيفون', 6, 6)];
    await open(sheet(counted));
    expect(text(root().querySelector('.side'))).toContain('فيه فرق من غير ملاحظة (خلاط)');
    button('اعتمد الجرد')!.click();
    await settle();
    expect(text(dialog())).toContain('صنف واحد · قطعتين هتنقص من الرصيد.');
    expect(text(dialog())).toContain('قيد تسوية بـ ٢٠ ج.م');
    button('اعتمد الجرد', dialog())!.click();
    await settle();
    backend.expectOne('/api/stock-counts/13/approve').flush(ok({ journalEntryNumber: 'JE-0009' }));
    await settle();
    backend
      .expectOne('/api/stock-counts/13')
      .flush(ok(sheet(counted, { status: 'Approved', canCount: false, journalEntryId: 9, journalEntryNumber: 'JE-0009' })));
    await settle();
    expect(text(root())).toContain('JE-0009');
    expect(root().querySelector('input[data-counted]')).toBeNull();
    expect(button('اعتمد الجرد')).toBeUndefined();
  });

  it('is read-only for who may not count, and the approval says what is missing', async () => {
    held.delete('Inventory.StockCounts.Approve');
    held.delete('Inventory.Stock.ViewCost');
    await open(sheet(twoLines.map((item) => ({ ...item, unitCost: null })), { canCount: false }));
    expect(box(1)).toBeNull();
    expect(button('الغي الجرد')).toBeUndefined();
    expect(text(root())).toContain('انت بتتفرج بس');
    expect(text(root())).not.toContain('صافي الفرق');
    expect(text(root().querySelector('.why'))).toBe('محتاج صلاحية اعتماد الجرد');
  });

  it('cancels with a reason, and opens the count again when someone closed it meanwhile', async () => {
    await open(sheet(twoLines));
    button('الغي الجرد')!.click();
    await settle();
    const reason = dialog().querySelector('textarea')!;
    reason.value = 'اتبدأ بالغلط';
    reason.dispatchEvent(new Event('input'));
    button('الغي الجرد', dialog())!.click();
    await settle();
    const call = backend.expectOne('/api/stock-counts/13/cancel');
    expect(call.request.body).toEqual({ reason: 'اتبدأ بالغلط' });
    call.flush(...refusal(409, 'StockCount.NotInProgress', 'الجرد ده اتقفل'));
    await settle();
    backend.expectOne('/api/stock-counts/13').flush(ok(sheet(twoLines, { status: 'Approved', canCount: false })));
    await settle();
    expect(button('الغي الجرد')).toBeUndefined();
  });

  it('shows only the differences, and keeps a line that is corrected meanwhile', async () => {
    await open(sheet([line(1, 'خلاط', 20, 18), line(2, 'سيفون', 6, 6)]));
    button('الفروقات بس')!.click();
    await settle();
    expect(box(2)).toBeNull();
    await write(box(1), '20', false);
    expect(box(1)).not.toBeNull();
    await write(box(1), '18');
  });

  it('starts a count in a warehouse I keep (D151) and opens it', async () => {
    held.delete('Inventory.StockCounts.Approve');
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/stores/count');
    await settle();
    const warehouse = (id: number, name: string, more = {}) => ({ id, name, isDefault: false, isMine: false, status: 'Active', ...more });
    const warehouses = ok([warehouse(1, 'السادات'), warehouse(2, 'القاهرة', { isMine: true }), warehouse(3, 'طنطا', { isMine: true, status: 'Counting' })]);
    backend.expectOne((request) => request.url === '/api/stock-counts').flush(ok({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 }));
    backend.expectOne('/api/lookups/warehouses?purpose=Any').flush(warehouses);
    await settle();
    button('+ ابدأ جرد')!.click();
    await settle();
    backend.expectOne('/api/lookups/warehouses?purpose=Any').flush(warehouses);
    await settle();
    const modal = document.querySelector<HTMLElement>('sr-start-count-modal')!;
    const options = [...modal.querySelectorAll('option')];
    expect(options.map(text)).toEqual(['اختار المخزن', 'القاهرة', 'طنطا — عليه جرد شغال']);
    expect(options[2].disabled).toBe(true);
    expect(modal.querySelector('select')!.value).toBe('2');
    button('ابدأ جرد', modal)!.click();
    await settle();
    const call = backend.expectOne((request) => request.method === 'POST' && request.url === '/api/stock-counts');
    expect(call.request.body).toEqual({ warehouseId: 2 });
    call.flush(ok({ id: 13, number: 'CNT-0013' }));
    await settle();
    backend.expectOne('/api/stock-counts/13').flush(ok(sheet(twoLines)));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/stores/count/13');
  });
});
