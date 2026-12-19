import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ModalService } from '../../shared/ui';
import { RequestModal } from './request-modal';
import { TransferDetailsPage } from './transfer-details-page';
import { TransferPage } from './transfer-page';
import { TransferRequestDetails } from './transfers.models';
import { TransfersPage } from './transfers-page';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message: string) =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;
const page = (items: readonly unknown[]) => ({ items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 });

const warehouse = (id: number, name: string, more = {}) => ({ id, name, isDefault: false, isMine: false, status: 'Active', ...more });
/** The Cairo keeper's view. */
const cairoKeeper = [
  warehouse(1, 'السادات', { isDefault: true }),
  warehouse(2, 'القاهرة', { isMine: true }),
  warehouse(3, 'طنطا', { status: 'Counting' }),
  warehouse(4, 'القديم', { status: 'Inactive' }),
];
const sadatKeeper = [warehouse(1, 'السادات', { isDefault: true, isMine: true }), warehouse(2, 'القاهرة')];
const mixer = { id: 12, code: 'P-12', name: 'خلاط', isActive: true, available: 32 };

describe('Transfers (screen 33)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const tab = { location: { href: '' }, close: vi.fn() };

  beforeEach(() => {
    held.clear();
    ['Transfers.View', 'Transfers.Create', 'Products.View'].forEach((code) => held.add(`Inventory.${code}`));
    tab.location.href = '';
    tab.close.mockReset();
    vi.spyOn(window, 'open').mockReturnValue(tab as unknown as Window);
    URL.createObjectURL = vi.fn(() => 'blob:slip');
    TestBed.configureTestingModule({
      providers: [
        provideRouter(
          [
            { path: 'stores/transfers', component: TransfersPage },
            { path: 'stores/transfers/new', component: TransferPage },
            { path: 'stores/transfers/:id', component: TransferDetailsPage },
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
    vi.restoreAllMocks();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  const root = () => harness.routeNativeElement!.parentElement!;
  const text = (element: Element | null) => element!.textContent!.replace(/\s+/g, ' ').trim();
  const find = <T extends HTMLElement = HTMLElement>(selector: string) => root().querySelector<T>(selector)!;
  const go = () => find<HTMLButtonElement>('.go button');
  const selected = (side: string) => find<HTMLSelectElement>(`select.${side}`).value;
  const products = (id: number) =>
    backend.expectOne((request) => request.url === '/api/lookups/products' && request.params.get('warehouseId') === String(id));

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  async function visit(url: string): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
  }

  async function flushWarehouses(warehouses: readonly unknown[]): Promise<void> {
    backend.expectOne('/api/lookups/warehouses?purpose=Any').flush(ok(warehouses));
    await settle();
  }

  /** The page opened from the mixer's file in Sadat, its line added. */
  async function openWithMixer(warehouses: readonly unknown[]): Promise<void> {
    await visit('/stores/transfers/new?from=1&product=12');
    await flushWarehouses(warehouses);
    products(1).flush(ok([mixer]));
    await settle();
  }

  async function write(element: HTMLInputElement | HTMLTextAreaElement, value: string): Promise<void> {
    element.value = value;
    element.dispatchEvent(new Event('input'));
    await settle();
  }

  async function pick(side: string, id: number): Promise<void> {
    const select = find<HTMLSelectElement>(`select.${side}`);
    select.value = String(id);
    select.dispatchEvent(new Event('change'));
    await settle();
  }

  describe('the transfer page', () => {
    it('brings goods to my warehouse, locks the one being counted and leaves out the inactive one', async () => {
      await visit('/stores/transfers/new');
      await flushWarehouses(cairoKeeper);
      expect([selected('from'), selected('to')]).toEqual(['1', '2']);
      const options = [...root().querySelectorAll<HTMLOptionElement>('select.from option')];
      expect(options).toHaveLength(4);
      expect(options[2].disabled).toBe(true); // already the target
      expect(options[3].disabled).toBe(true);
      expect(text(options[3])).toContain('عليه جرد شغال');
      expect(text(find('.go'))).toContain('ضيف منتج واحد على الأقل');
    });

    it('moves my own goods at once, opens the slip and goes to the transfer', async () => {
      await openWithMixer(sadatKeeper);
      expect(text(go())).toBe('أكّد التحويل واطبع الإذن');
      expect(text(find('.go'))).toContain('اختار المخزن اللي هتحوّل له');
      await pick('to', 2);
      await write(find<HTMLInputElement>('.quantity input'), '٢٫٥');
      go().click();
      const call = backend.expectOne('/api/stock-transfers');
      expect(call.request.body).toEqual({ fromWarehouseId: 1, toWarehouseId: 2, note: null, lines: [{ productId: 12, quantity: 2.5 }] });
      call.flush(ok({ id: 94, number: 'TR-0094' }));
      await settle();
      backend.expectOne('/api/stock-transfers/94/print').flush(new Blob());
      await settle();
      expect(tab.location.href).toBe('blob:slip');
      expect(TestBed.inject(Router).url).toBe('/stores/transfers/94');
      backend.expectOne('/api/stock-transfers/94').flush(...refusal(404, 'Transfer.NotFound', 'x'));
      await settle();
    });

    it('still goes to the transfer when only its slip failed', async () => {
      await openWithMixer(sadatKeeper);
      await pick('to', 2);
      go().click();
      backend.expectOne('/api/stock-transfers').flush(ok({ id: 94, number: 'TR-0094' }));
      await settle();
      backend.expectOne('/api/stock-transfers/94/print').error(new ProgressEvent('error'));
      await settle();
      expect(tab.close).toHaveBeenCalled();
      expect(TestBed.inject(Router).url).toBe('/stores/transfers/94');
      backend.expectOne('/api/stock-transfers/94').flush(...refusal(404, 'Transfer.NotFound', 'x'));
      await settle();
    });

    it("asks another warehouse's keeper, with a reason (D146)", async () => {
      await openWithMixer(cairoKeeper);
      expect(text(go())).toBe('ابعت الطلب لأمين المخزن');
      expect(text(find('.go'))).toContain('اكتب سبب الطلب');
      await write(find<HTMLTextAreaElement>('textarea'), 'عندي طلبية بكرة');
      go().click();
      const call = backend.expectOne('/api/stock-transfers/requests');
      expect(call.request.body).toEqual({
        fromWarehouseId: 1,
        toWarehouseId: 2,
        reason: 'عندي طلبية بكرة',
        lines: [{ productId: 12, quantity: 1 }],
      });
      call.flush(ok(5));
      await settle();
      expect(window.open).not.toHaveBeenCalled();
      expect(TestBed.inject(Router).url).toBe('/stores/transfers?tab=requests');
      backend.expectOne('/api/lookups/warehouses?purpose=Any').flush(ok([]));
      backend.match(() => true).forEach((request) => request.flush(ok(page([]))));
      await settle();
    });

    it('moves at once out of any warehouse with the approve permission', async () => {
      held.add('Inventory.Transfers.Approve');
      await openWithMixer(cairoKeeper);
      expect(text(go())).toBe('أكّد التحويل واطبع الإذن');
    });

    it('refuses more than what is there, or more than three decimals', async () => {
      await openWithMixer(cairoKeeper);
      const box = find<HTMLInputElement>('.quantity input');
      await write(box, '40');
      expect(text(find('.lines'))).toContain('متاح ٣٢ بس — قلّل الكمية');
      expect(text(find('.go'))).toContain('سطر واحد محتاج تصليح');
      go().click();
      await write(box, '1.2345');
      expect(text(find('.lines'))).toContain('لحد ٣ أرقام عشرية');
    });

    it('keeps the lines when the source changes and reads what it holds again (D144)', async () => {
      await openWithMixer([...sadatKeeper, warehouse(5, 'الإسكندرية')]);
      await pick('from', 5);
      expect(text(find('.lines'))).toContain('بنشوف المتاح');
      products(5).flush(ok([]));
      await settle();
      expect(text(find('.lines'))).toContain('مفيش منه في الإسكندرية');
    });

    it('a refusal keeps the warehouses and what was typed, and shows what is left', async () => {
      await openWithMixer(sadatKeeper);
      await pick('to', 2);
      await write(find<HTMLInputElement>('.quantity input'), '20');
      go().click();
      backend.expectOne('/api/stock-transfers').flush(...refusal(409, 'Stock.InsufficientQuantity', 'الرصيد مش كفاية'));
      await settle();
      products(1).flush(ok([{ ...mixer, available: 8 }]));
      await flushWarehouses(sadatKeeper);
      expect(tab.close).toHaveBeenCalled();
      expect([selected('from'), selected('to')]).toEqual(['1', '2']);
      expect(text(find('sr-note'))).toContain('الرصيد مش كفاية');
      expect(text(find('.lines'))).toContain('متاح ٨ بس');
      expect(find<HTMLInputElement>('.quantity input').value).toBe('20');
    });

    it('asks before leaving only when there are lines', async () => {
      await openWithMixer(cairoKeeper);
      const instance = harness.routeDebugElement!.componentInstance as TransferPage;
      expect(instance.hasUnsavedChanges()).toBe(true);
      find('.remove').click();
      await settle();
      expect(instance.hasUnsavedChanges()).toBe(false);
    });
  });

  it('lists the transfers with a link to each, and my requests on their tab', async () => {
    await visit('/stores/transfers');
    await flushWarehouses(cairoKeeper);
    const row = { id: 94, number: 'TR-0094', date: '2026-12-19T10:00:00Z', fromName: 'السادات', toName: 'القاهرة', reason: 'WarehouseClosing', itemCount: 3, totalQuantity: 60, createdBy: 'هاني' };
    backend.expectOne('/api/stock-transfers?page=1&pageSize=25').flush(ok(page([row])));
    await settle();
    expect(find('tbody a').getAttribute('href')).toBe('/stores/transfers/94');
    expect(text(find('tbody'))).toContain('إيقاف المخزن');

    root().querySelectorAll<HTMLButtonElement>('[role=tab]')[1].click();
    await settle();
    const asked = { id: 5, approvalId: 70, requestedAt: '2026-12-19T10:00:00Z', fromName: 'السادات', toName: 'القاهرة', itemCount: 1, totalQuantity: 20, approvedQuantity: 8, status: 2, decidedByName: 'هاني', decidedAt: null, decisionReason: null, transferId: 94, transferNumber: 'TR-0094' };
    backend.expectOne('/api/stock-transfers/requests?page=1&pageSize=25').flush(ok(page([asked])));
    backend.match((request) => request.url === '/api/stock-transfers').forEach((request) => request.flush(ok(page([row]))));
    await settle();
    expect(text(find('tbody'))).toContain('اتوافق');
    expect(text(find('tbody'))).toContain('٨');
  });

  it('shows a transfer, with the cost only for who may see it', async () => {
    const transfer = { id: 94, number: 'TR-0094', date: '2026-12-19T10:00:00Z', fromName: 'السادات', toName: 'القاهرة', reason: 'Normal', note: 'مستعجل', totalQuantity: 60, createdBy: 'هاني', lines: [{ productId: 12, code: 'P-12', name: 'خلاط', quantity: 60, unitCost: null }] };
    await visit('/stores/transfers/94');
    backend.expectOne('/api/stock-transfers/94').flush(ok(transfer));
    await settle();
    expect(text(find('h1'))).toContain('TR-0094');
    expect(text(root())).toContain('مستعجل');
    expect(text(root())).toContain('٦٠ قطعة');
    expect(text(root())).not.toContain('تكلفة الوحدة');
  });

  describe('a request', () => {
    const request: TransferRequestDetails = {
      id: 5,
      approvalId: 70,
      requestedAt: '2026-12-19T10:00:00Z',
      requestedByName: 'سمير',
      fromName: 'السادات',
      toName: 'القاهرة',
      reason: 'طلبية',
      status: 1,
      decidedByName: null,
      decidedAt: null,
      decisionReason: null,
      transferId: null,
      transferNumber: null,
      canDecide: true,
      blockedReason: null,
      lines: [
        { productId: 12, code: 'P-12', name: 'خلاط', quantity: 20, available: 8, approvedQuantity: null },
        { productId: 13, code: 'P-13', name: 'محبس', quantity: 5, available: 50, approvedQuantity: null },
      ],
    };
    const modal = () => document.querySelector<HTMLElement>('sr-request-modal')!;
    const button = (label: string) => [...modal().querySelectorAll('button')].find((item) => text(item) === label);

    async function openRequest(isMine: boolean, more: Partial<TransferRequestDetails> = {}) {
      await visit('/');
      const ref = TestBed.inject(ModalService).open<boolean>(RequestModal, { data: { id: 5, isMine } });
      const closed = vi.fn();
      ref.closed.subscribe(closed);
      await settle();
      backend.expectOne('/api/stock-transfers/requests/5').flush(ok({ ...request, ...more }));
      await settle();
      return closed;
    }

    it('starts at what can be sent, takes zero for a line, and approves (D148)', async () => {
      const closed = await openRequest(false);
      const boxes = [...modal().querySelectorAll('input')];
      expect(boxes.map(({ value }) => value)).toEqual(['٨', '٥']);
      await write(boxes[1], '1.2345');
      expect(text(modal())).toContain('اكتب صفر أو أكبر');
      await write(boxes[1], '0');
      button('وافق وانقل البضاعة')!.click();
      const call = backend.expectOne('/api/stock-transfers/requests/5/approve');
      expect(call.request.body).toEqual({ lines: [{ productId: 12, quantity: 8 }, { productId: 13, quantity: 0 }] });
      call.flush(ok({ id: 94, number: 'TR-0094' }));
      await settle();
      expect(text(modal())).toContain('TR-0094');
      button('خلصت')!.click();
      expect(closed).toHaveBeenCalledWith(true);
    });

    it('may send more than was asked, up to what the source holds (D149)', async () => {
      await openRequest(false);
      const box = modal().querySelectorAll('input')[1];
      await write(box, '51');
      expect(text(modal())).toContain('متاح ٥٠ بس');
      await write(box, '50');
      button('وافق وانقل البضاعة')!.click();
      const call = backend.expectOne('/api/stock-transfers/requests/5/approve');
      expect(call.request.body).toEqual({ lines: [{ productId: 12, quantity: 8 }, { productId: 13, quantity: 50 }] });
      call.flush(ok({ id: 94, number: 'TR-0094' }));
      await settle();
    });

    it("can't be approved with nothing in it", async () => {
      await openRequest(false);
      for (const box of modal().querySelectorAll('input')) {
        await write(box, '0');
      }
      expect(text(modal())).toContain('كل الكميات صفر');
      button('وافق وانقل البضاعة')!.click();
      backend.expectNone('/api/stock-transfers/requests/5/approve');
    });

    it('is withdrawn by its requester while it waits', async () => {
      const closed = await openRequest(true, { canDecide: false });
      expect(modal().querySelector('input')).toBeNull();
      button('اسحب الطلب')!.click();
      backend.expectOne('/api/approvals/70/withdraw').flush(ok(null));
      await settle();
      expect(closed).toHaveBeenCalledWith(true);
    });
  });
});
