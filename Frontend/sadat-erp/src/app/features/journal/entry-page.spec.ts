import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { EntryPage } from './entry-page';
import { JournalEntryDetail } from './journal.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string, errors: Record<string, string[]> | null = null) =>
  [{ isSuccess: false, statusCode, code, message, errors }, { status: statusCode, statusText: 'x' }] as const;

const accounts = [
  { id: 57, code: '5.4.2', name: 'مصروفات نقل وشحن', kind: 'Normal', isPostable: true },
  { id: 7, code: '1.1.1.1', name: 'الخزنة الرئيسية', kind: 'Cash', isPostable: true },
];

const posted = (more: Partial<JournalEntryDetail> = {}): JournalEntryDetail => ({
  id: 40,
  entryNumber: 'JE-0040',
  entryDate: '2026-10-19',
  status: 'Posted',
  source: 'Manual',
  manualType: 'Adjustment',
  referenceNo: 'BILL-7712',
  description: 'تسوية عهدة',
  lines: [
    { id: 1, accountId: 57, accountCode: '5.4.2', accountName: 'مصروفات نقل وشحن', description: null, debit: 500, credit: 0 },
    { id: 2, accountId: 7, accountCode: '1.1.1.1', accountName: 'الخزنة الرئيسية', description: 'كاش', debit: 0, credit: 500 },
  ],
  totalDebit: 500,
  totalCredit: 500,
  difference: 0,
  canEdit: false,
  canPost: false,
  postBlockedReason: 'القيد مرحّل',
  canReverse: true,
  reverseBlockedReason: null,
  reversedBy: null,
  reversalOf: null,
  link: null,
  createdByName: 'منى عبد الله',
  createdAt: '2026-10-19T08:40:00Z',
  postedByName: 'هشام عادل',
  postedAt: '2026-10-19T09:00:00Z',
  rowVersion: 'AAAA',
  ...more,
});

describe('EntryPage (screen 38)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn(), askReason: vi.fn() };

  beforeAll(() => (Element.prototype.scrollIntoView ??= () => undefined));

  beforeEach(() => {
    held.clear();
    ['View', 'Create', 'Post', 'Reverse'].forEach((action) => held.add(`Accounting.JournalEntries.${action}`));
    confirm.ask.mockReset();
    confirm.askReason.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'accounts/journal/new', component: EntryPage },
            { path: 'accounts/journal/:id', component: EntryPage },
            { path: 'accounts/journal', children: [] },
          ],
          withComponentInputBinding(),
        ),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { user: signal({ id: 'u-1' }), can: (code: string) => held.has(code) } },
        { provide: ConfirmService, useValue: confirm },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  const root = () => harness.routeNativeElement!;
  const all = (selector: string) => [...root().querySelectorAll<HTMLElement>(selector)];
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();
  const button = (label: string) => all('button').find((b) => text(b) === label) as HTMLButtonElement | undefined;
  const reasonOf = (b: HTMLButtonElement) => text(document.getElementById(b.getAttribute('aria-describedby')!)!);
  const rows = () => all('.row:not(.header):not(.total)');
  const cell = (row: number, column: number) => rows()[row].querySelectorAll<HTMLInputElement>('input')[column];

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function open(url: string, entry?: JournalEntryDetail): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    if (entry) {
      backend.expectOne(`/api/journal-entries/${entry.id}`).flush(ok(entry));
      await settle();
    }
  }

  function type(input: HTMLInputElement, value: string): void {
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  /** Picks an account in line `row` through its combobox. */
  async function pickAccount(row: number, id: number): Promise<void> {
    const box = cell(row, 0);
    box.dispatchEvent(new Event('focus'));
    await settle();
    backend.expectOne((request) => request.url === '/api/lookups/accounts').flush(ok(accounts));
    await settle();
    const option = [...document.querySelectorAll<HTMLElement>('[role=option]')].find((item) => item.textContent!.includes(accounts.find((a) => a.id === id)!.name))!;
    option.click();
    await settle();
  }

  async function fillHead(): Promise<void> {
    const select = root().querySelector<HTMLSelectElement>('select')!;
    select.value = 'OperatingExpenses';
    select.dispatchEvent(new Event('input'));
    select.dispatchEvent(new Event('change'));
    type(all('.head input[type=text]').at(-1) as HTMLInputElement, 'مصاريف شحن');
    await settle();
  }

  it('starts with two empty lines, today, and «رحّل» locked with its reason', async () => {
    await open('/accounts/journal/new');
    expect(rows().length).toBe(2);
    expect(text(root().querySelector('.balance')!)).toContain('اكتب المبالغ في السطور.');
    expect(reasonOf(button('رحّل القيد')!)).toBe('محتاج سطرين على الأقل فيهم مبالغ.');
    expect(button('امسح المسودة')).toBeUndefined();
  });

  it('shows the difference live and unlocks posting once debit equals credit (D121)', async () => {
    await open('/accounts/journal/new');
    type(cell(0, 2), '5040');
    type(cell(1, 3), '4920');
    await settle();
    expect(text(root().querySelector('.balance-value')!)).toBe('الفرق ١٢٠');
    expect(text(root().querySelector('.balance-text')!)).toBe('المدين أكبر من الدائن بـ ١٢٠ ج.م');
    expect(reasonOf(button('رحّل القيد')!)).toBe('مقفول لحد ما المدين يساوي الدائن');
    type(cell(1, 3), '5040');
    await settle();
    expect(text(root().querySelector('.balance-value')!)).toBe('متوازن');
    expect(button('رحّل القيد')!.getAttribute('aria-describedby')).toBeNull();
  });

  it('typing on one side empties the other', async () => {
    await open('/accounts/journal/new');
    type(cell(0, 3), '100');
    await settle();
    type(cell(0, 2), '50');
    await settle();
    expect(cell(0, 3).value).toBe('');
    expect(cell(0, 2).value).toBe('50');
  });

  it('without the post permission says why', async () => {
    held.delete('Accounting.JournalEntries.Post');
    await open('/accounts/journal/new');
    expect(reasonOf(button('رحّل القيد')!)).toBe('ملكش صلاحية ترحيل القيود.');
  });

  it('a line with an amount and no account is caught on saving, not while typing', async () => {
    await open('/accounts/journal/new');
    await fillHead();
    type(cell(0, 2), '100');
    await settle();
    expect(root().querySelector('.row-error')).toBeNull();
    button('احفظ كمسودة')!.click();
    await settle();
    expect(text(root().querySelector('.row-error')!)).toBe('اختار الحساب.');
  });

  it('saves a draft without the blank lines, then opens it', async () => {
    await open('/accounts/journal/new');
    await fillHead();
    await pickAccount(0, 57);
    type(cell(0, 2), '3,200');
    await settle();
    button('+ سطر جديد')!.click();
    await settle();
    expect(rows().length).toBe(3);
    button('احفظ كمسودة')!.click();
    await settle();
    const request = backend.expectOne('/api/journal-entries');
    expect(request.request.method).toBe('POST');
    expect(request.request.body.lines).toEqual([{ accountId: 57, description: null, debit: 3200, credit: 0 }]);
    expect(request.request.body.post).toBe(false);
    expect(request.request.body.manualType).toBe('OperatingExpenses');
    request.flush(ok({ id: 92, entryNumber: null }));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/accounts/journal/92');
    backend.expectOne('/api/journal-entries/92').flush(ok(posted({ id: 92, entryNumber: null, status: 'Draft', canEdit: true, canReverse: false })));
    await settle();
    expect(button('امسح المسودة')).toBeDefined();
  });

  it('puts a server line error on the line it came from', async () => {
    await open('/accounts/journal/new');
    await fillHead();
    await pickAccount(1, 7);
    type(cell(1, 3), '10');
    await settle();
    button('احفظ كمسودة')!.click();
    await settle();
    backend.expectOne('/api/journal-entries').flush(...refusal(400, 'Common.ValidationFailed', 'x', { 'lines[0].accountId': ['الحساب ده موقوف.'] }));
    await settle();
    const errors = all('.row-error');
    expect(errors.length).toBe(1);
    expect(text(errors[0])).toBe('الحساب ده موقوف.');
    expect(rows()[1].nextElementSibling).toBe(errors[0]);
  });

  it('a posted entry is read-only; «اعكس القيد» asks the reason and opens the reversal', async () => {
    await open('/accounts/journal/40', posted());
    expect(root().querySelector('form')).toBeNull();
    expect(all('table.read tbody tr').length).toBe(2);
    expect(text(root())).toContain('تسوية');
    confirm.askReason.mockResolvedValue('اتقيد بالغلط');
    button('اعكس القيد')!.click();
    await settle();
    const request = backend.expectOne('/api/journal-entries/40/reverse');
    expect(request.request.body).toEqual({ reason: 'اتقيد بالغلط' });
    request.flush(ok({ id: 95, entryNumber: 'JE-0095' }));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/accounts/journal/95');
    backend.expectOne('/api/journal-entries/95').flush(ok(posted({ id: 95, entryNumber: 'JE-0095', canReverse: false, reverseBlockedReason: 'القيد العكسي مبيتعكسش', reversalOf: { id: 40, entryNumber: 'JE-0040' } })));
    await settle();
    expect(reasonOf(button('اعكس القيد')!)).toBe('القيد العكسي مبيتعكسش');
    expect(text(root())).toContain('JE-0040');
  });
});
