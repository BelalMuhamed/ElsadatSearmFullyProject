import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { TopCounts } from '../../layout/topbar/top-counts.service';
import { formatAgo } from '../../shared/text/ago';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { ToastService } from '../../shared/ui/toast/toast';
import { UserActions } from '../users/user-actions';
import { ApprovalsPage } from './approvals-page';
import { ApprovalItem, approvalStatus, approvalType } from './approvals.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const request = (id: number, more: Partial<ApprovalItem> = {}): ApprovalItem => ({
  id,
  type: approvalType.permissionRequest,
  group: 5,
  subjectId: null,
  title: `يوسف عايز «الفواتير ${id} · عرض»`,
  details: 'فئته «محاسب»',
  blockedReason: null,
  reason: 'محتاج أراجع الأسعار',
  requestedById: 'u-2',
  requestedByName: 'يوسف هاني',
  requestedAt: new Date(Date.now() - 5 * 3_600_000).toISOString(),
  isOverdue: false,
  link: null,
  isSensitive: false,
  status: approvalStatus.pending,
  decidedByName: null,
  decidedAt: null,
  decisionReason: null,
  ...more,
});
const forgotten = request(9, {
  type: approvalType.passwordReset,
  title: 'محمد سعيد · نسي كلمة المرور',
  details: 'بيدخل بـ m.said',
  blockedReason: 'من صفحة المستخدم',
  requestedById: null,
  requestedByName: null,
  isOverdue: true,
  link: { kind: 'User', id: 'u-9', name: 'محمد سعيد' },
});
const summary = (count: number, overdue = 0) => ({
  total: count,
  overdue,
  byType: [
    { type: 5, group: 4, count: 0 },
    { type: 7, group: 5, count },
  ],
});

describe('ApprovalsPage (screen 9)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };
  const toast = { success: vi.fn(), error: vi.fn() };
  const counts = { refresh: vi.fn() };
  const userActions = { showTemporaryPassword: vi.fn() };

  beforeEach(() => {
    localStorage.clear();
    held.clear();
    [confirm.ask, toast.success, toast.error, counts.refresh, userActions.showTemporaryPassword].forEach((mock) => mock.mockReset());
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'approvals', component: ApprovalsPage }]),
        provideHttpClient(withInterceptors([apiInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { can: (code: string) => held.has(code) } },
        { provide: ConfirmService, useValue: confirm },
        { provide: ToastService, useValue: toast },
        { provide: TopCounts, useValue: counts },
        { provide: UserActions, useValue: userActions },
      ],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    backend.verify();
    localStorage.clear();
  });

  const root = () => harness.routeNativeElement!.parentElement!;
  const all = (selector: string) => [...root().querySelectorAll<HTMLElement>(selector)];
  const find = <T extends HTMLElement>(selector: string) => root().querySelector<T>(selector)!;
  const clean = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();
  const rows = () => all('tbody tr');
  const button = (row: HTMLElement, label: string) => [...row.querySelectorAll('button')].find((b) => clean(b) === label)!;
  const listCall = () => backend.expectOne((call) => call.method === 'GET' && call.url === '/api/approvals');
  const page = (items: readonly ApprovalItem[], total = items.length) => ok({ items, page: 1, pageSize: 25, totalCount: total, totalPages: 1 });

  // Not `whenStable`: what is still being read keeps the page unstable until it is flushed.
  async function settle(): Promise<void> {
    for (let turn = 0; turn < 2; turn++) {
      await new Promise((done) => setTimeout(done));
      harness.detectChanges();
    }
  }

  async function open(items: readonly ApprovalItem[], query = '', counted = summary(items.length)): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/approvals' + query);
    await expectReload(items, counted);
  }

  /** What every decision reads again: the page and the numbers. */
  async function expectReload(items: readonly ApprovalItem[], counted = summary(items.length)): Promise<void> {
    listCall().flush(page(items));
    backend.expectOne('/api/approvals/summary').flush(ok(counted));
    await settle();
  }

  it('a cancel request opens its invoice, for who may view it', async () => {
    const cancel = request(3, { type: approvalType.purchaseInvoiceCancel, link: { kind: 'PurchaseInvoice', id: '40', name: 'PUR-0012' } });
    held.add('Purchases.Invoices.View');
    await open([cancel]);
    expect(rows()[0].querySelector('a.title')!.getAttribute('href')).toBe('/purchases/invoices/40');
  });

  it('lists what waits for me: who, why, since when, and the tabs with something in them', async () => {
    await open([request(1, { isSensitive: true }), forgotten], '', summary(2, 1));
    expect(all('[role=tab]').map(clean)).toEqual(['الكل ٢', 'صلاحيات وكلمات مرور ٢']);
    expect(clean(find('.overdue'))).toBe('طلب واحد عدّى عليه أكتر من ٢٤ ساعة');
    const [first, second] = rows();
    expect(clean(first.querySelector('.line')!)).toBe('يوسف عايز «الفواتير 1 · عرض»حساسة▲');
    expect(clean(first.querySelector('.about')!)).toBe('فئته «محاسب» · السبب: «محتاج أراجع الأسعار»');
    expect(clean(first.querySelector('.who')!)).toBe('يوسف هانيمن ٥ ساعات');
    expect(first.querySelector('.late')).toBeNull();
    expect(clean(second.querySelector('.about')!)).toBe('بيدخل بـ m.said');
    expect(second.querySelector('.late')).not.toBeNull();
    expect(all('input[type=checkbox]')).toHaveLength(0);
  });

  it('approves, then reads the page and the numbers again', async () => {
    await open([request(1), request(2)]);
    button(rows()[0], 'اديله الصلاحية').click();
    const call = backend.expectOne('/api/approvals/1/approve');
    expect(call.request.method).toBe('POST');
    call.flush(ok({ id: 1 }));
    await settle();
    await expectReload([request(2)]);
    expect(toast.success).toHaveBeenCalledWith('اتوافق على الطلب.');
    expect(counts.refresh).toHaveBeenCalledOnce();
    expect(rows()).toHaveLength(1);
  });

  it('says so when someone else answered first, and shows what is left', async () => {
    await open([request(1)]);
    button(rows()[0], 'اديله الصلاحية').click();
    backend.expectOne('/api/approvals/1/approve').flush(...refusal(409, 'Approval.AlreadyDecided', 'اتاخد فيه قرار خلاص'));
    await settle();
    await expectReload([]);
    expect(toast.error).toHaveBeenCalledWith('اتاخد فيه قرار خلاص');
    expect(clean(find('sr-state'))).toContain('مفيش حاجة مستنياك');
  });

  it("locks a request I can't grant, with why", async () => {
    await open([request(1, { blockedReason: 'مينفعش تدّي صلاحية مش عندك' })]);
    expect(clean(find('.blocked'))).toBe('مينفعش تدّي صلاحية مش عندك');
    button(rows()[0], 'اديله الصلاحية').click();
    await settle();
    backend.expectNone('/api/approvals/1/approve');
  });

  it('rejects with a reason written in the row', async () => {
    await open([request(1), forgotten]);
    button(rows()[1], 'رفض').click();
    await settle();
    expect(clean(rows()[1])).toContain('فالسبب بيتسجل بس');
    button(rows()[1], 'تراجع').click();
    await settle();
    expect(document.activeElement).toBe(button(rows()[1], 'رفض'));

    button(rows()[0], 'رفض').click();
    await settle();
    const box = find<HTMLTextAreaElement>('textarea');
    expect(document.activeElement).toBe(box);
    expect(clean(rows()[0])).toContain('السبب بيوصل لـ يوسف هاني في إشعار');
    find('.reject-now').click();
    await settle();
    expect(clean(find('.errt'))).toBe('اكتب سبب الرفض.');
    box.value = ' اطلبها من مديرك ';
    box.dispatchEvent(new Event('input'));
    await settle();
    find('.reject-now').click();
    await settle();
    const call = backend.expectOne('/api/approvals/1/reject');
    expect(call.request.body).toEqual({ reason: 'اطلبها من مديرك' });
    call.flush(ok({ id: 1 }));
    await settle();
    await expectReload([forgotten]);
    expect(root().querySelector('textarea')).toBeNull();
  });

  it('answers a forgotten password with a temporary one, from its row (D94)', async () => {
    await open([forgotten]);
    expect(rows()[0].querySelector('a')).toBeNull();
    userActions.showTemporaryPassword.mockResolvedValueOnce(false);
    button(rows()[0], 'اعمل كلمة مرور مؤقتة').click();
    await settle();
    userActions.showTemporaryPassword.mockResolvedValueOnce(true);
    button(rows()[0], 'اعمل كلمة مرور مؤقتة').click();
    await settle();
    expect(userActions.showTemporaryPassword).toHaveBeenLastCalledWith({ id: 'u-9', fullName: 'محمد سعيد' });
    await expectReload([]);
  });

  it("links a forgotten password to its user's page when I may open it", async () => {
    held.add('Admin.UserPermissions.View');
    await open([forgotten]);
    expect(find('a.title').getAttribute('href')).toBe('/admin/users/u-9');
  });

  it('shows the answered ones, with who and why (D95)', async () => {
    await open([request(1)]);
    [...find('sr-seg').querySelectorAll('button')].find((b) => clean(b) === 'اتردّ عليها')!.click();
    await settle();
    const call = listCall();
    expect(call.request.params.get('view')).toBe('Decided');
    backend.expectOne('/api/approvals/summary').flush(ok(summary(1)));
    const decided = { decidedByName: 'هشام عادل', decidedAt: new Date().toISOString() };
    call.flush(page([request(3, { ...decided, status: approvalStatus.rejected, decisionReason: 'مش شغلك' }), request(2, { ...decided, status: approvalStatus.approved })]));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/approvals?view=Decided');
    expect(clean(rows()[0].querySelector('.answer')!)).toMatch(/^اترفض ?هشام عادل · النهارده .* ?«مش شغلك»$/);
    expect(clean(rows()[1].querySelector('.answer')!)).toMatch(/^اتوافق/);
    expect(all('.buttons')).toHaveLength(0);
    expect(all('[role=tab]').map(clean)).toEqual(['الكل', 'إجازات وقروض', 'صلاحيات وكلمات مرور']);
  });

  it('tells someone who decides nothing', async () => {
    await open([], '', { total: 0, overdue: 0, byType: [] });
    expect(clean(find('sr-state'))).toContain('مفيش نوع طلبات موافقته عليك دلوقتي.');
  });

  describe('several at once (D41, D96)', () => {
    const items = [request(1), request(2, { isSensitive: true }), request(3, { blockedReason: 'مش عندك' }), forgotten];
    const boxes = () => all('tbody input[type=checkbox]') as HTMLInputElement[];

    it('inside a tab: only what can be approved, and the confirm names the sensitive ones', async () => {
      await open(items, '?group=Access');
      expect(boxes().map((box) => box.disabled)).toEqual([false, false, true, true]);
      find('thead input').click();
      await settle();
      expect(clean(find('.bulk span'))).toBe('اخترت طلبين');
      confirm.ask.mockResolvedValueOnce(false);
      find('.approve-picked').click();
      await settle();
      expect(confirm.ask.mock.lastCall![0]).toMatchObject({
        title: 'توافق على طلبين؟',
        message: 'فيهم صلاحيات حساسة ▲، اتأكد منها:',
        consequences: ['يوسف عايز «الفواتير 2 · عرض»'],
      });
    });

    it('approves each on its own, and says which were not', async () => {
      await open(items, '?group=Access');
      find('thead input').click();
      await settle();
      confirm.ask.mockResolvedValueOnce(true);
      find('.approve-picked').click();
      await settle();
      const call = backend.expectOne('/api/approvals/approve-bulk');
      expect(call.request.body).toEqual({ type: 7, ids: [1, 2] });
      call.flush(ok([{ id: 1, succeeded: true, code: null, message: null }, { id: 2, succeeded: false, code: 'x', message: 'اتاخد فيه قرار' }]));
      await settle();
      await expectReload(items.slice(2));
      expect(toast.success).toHaveBeenCalledWith('اتوافق على طلب واحد.');
      expect(clean(find('.failures li'))).toBe('يوسف عايز «الفواتير 2 · عرض»: اتاخد فيه قرار');
      expect(root().querySelector('.bulk')).toBeNull();
    });
  });

  it('says how long something has waited', () => {
    const now = Date.parse('2026-12-11T12:00:00Z');
    const ago = (value: string) => formatAgo('ar-EG', value, now);
    expect(['2026-12-11T12:00:05Z', '2026-12-11T11:58:00Z', '2026-12-11T01:00:00Z', '2026-12-10T11:00:00Z', '2026-12-08T11:00:00Z', ''].map(ago)).toEqual([
      'دلوقتي',
      'من دقيقتين',
      'من ١١ ساعة',
      'من يوم',
      'من ٣ أيام',
      '',
    ]);
  });
});
