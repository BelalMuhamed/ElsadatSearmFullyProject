import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { apiInterceptor } from '../../core/api/api.interceptor';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { ToastService } from '../../shared/ui/toast/toast';
import { ChartPage } from './chart-page';
import { AccountDetail, AccountTreeItem } from './accounts.models';

const ok = (data: unknown) => ({ isSuccess: true, statusCode: 200, data });
const refusal = (statusCode: number, code: string, message = 'x') =>
  [{ isSuccess: false, statusCode, code, message }, { status: statusCode, statusText: 'x' }] as const;

const account = (id: number, parentId: number | null, code: string, name: string, more: Partial<AccountTreeItem> = {}): AccountTreeItem => ({
  id,
  parentId,
  code,
  name,
  type: 'Assets',
  depth: code.split('.').length - 1,
  isLeaf: false,
  isActive: true,
  isSystem: true,
  kind: 'Normal',
  balance: 0,
  isMatch: true,
  ...more,
});

const tree: AccountTreeItem[] = [
  account(1, null, '1', 'الأصول', { balance: 2_840_000 }),
  account(10, 1, '1.1', 'الأصول المتداولة', { balance: 2_210_000 }),
  account(30, 10, '1.1.1', 'النقدية والبنوك', { balance: 312_400 }),
  account(7, 30, '1.1.1.1', 'الخزنة الرئيسية', { balance: 312_400, isLeaf: true, kind: 'Cash' }),
  account(5, null, '5', 'المصروفات', { type: 'Expenses', balance: -1200 }),
  account(51, 5, '5.1', 'إيجارات قديمة', { type: 'Expenses', isLeaf: true, isSystem: false, isActive: false, balance: -1200 }),
];

const detail = (id: number, more: Partial<AccountDetail> = {}): AccountDetail => {
  const item = tree.find((candidate) => candidate.id === id)!;
  return {
    id,
    code: item.code,
    name: item.name,
    nameAr: item.name,
    nameEn: null,
    type: item.type,
    nature: 'Debit',
    parentName: tree.find((candidate) => candidate.id === item.parentId)?.name ?? null,
    kind: item.kind,
    allowsCashOrBank: false,
    isLeaf: item.isLeaf,
    isActive: item.isActive,
    isSystem: item.isSystem,
    balance: item.balance,
    childCount: tree.filter((candidate) => candidate.parentId === id).length,
    childrenAreAutomatic: false,
    systemNote: item.isSystem ? 'السيستم بيقيد عليه' : null,
    canAddChild: true,
    addChildBlockedReason: null,
    canDeactivate: !item.isSystem,
    deactivateBlockedReason: item.isSystem ? 'حساب نظامي' : null,
    canActivate: !item.isActive,
    activateBlockedReason: null,
    linkedParty: null,
    ...more,
  };
};

describe('ChartPage (screen 39)', () => {
  let backend: HttpTestingController;
  let harness: RouterTestingHarness;
  const held = new Set<string>();
  const confirm = { ask: vi.fn() };
  /** What `GET /api/accounts/{id}` answers in this test. */
  let details: Record<number, AccountDetail>;

  beforeEach(() => {
    held.clear();
    ['View', 'Create', 'Update', 'Export'].forEach((action) => held.add(`Accounting.Accounts.${action}`));
    confirm.ask.mockReset();
    details = Object.fromEntries(tree.map((item) => [item.id, detail(item.id)]));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'accounts/chart', component: ChartPage }], withComponentInputBinding()),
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

  const root = () => harness.routeNativeElement!.parentElement!;
  const all = (selector: string) => [...root().querySelectorAll<HTMLElement>(selector)];
  const text = (element: Element) => element.textContent!.replace(/\s+/g, ' ').trim();
  const button = (label: string) => all('button').find((b) => text(b) === label) as HTMLButtonElement | undefined;
  const codes = () => all('[role=treeitem] .code').map(text);
  const row = (code: string) => all('[role=treeitem]').find((item) => text(item.querySelector('.code')!) === code)!;

  async function settle(): Promise<void> {
    for (let turn = 0; turn < 3; turn++) {
      await new Promise((done) => setTimeout(done));
      TestBed.tick();
      harness.detectChanges();
    }
  }

  /** Answers every open tree and account read, as many rounds as they come. */
  async function serve(items: readonly AccountTreeItem[] = tree): Promise<TestRequest[]> {
    const served: TestRequest[] = [];
    for (let round = 0; round < 4; round++) {
      const open = backend.match((request) => request.method === 'GET' && request.url.startsWith('/api/accounts'));
      for (const request of open) {
        const id = Number(request.request.url.split('/').pop());
        request.flush(ok(Number.isInteger(id) ? details[id] : items));
        served.push(request);
      }
      await settle();
    }
    return served;
  }

  async function open(query = '', items: readonly AccountTreeItem[] = tree): Promise<void> {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/accounts/chart' + query);
    await serve(items);
  }

  function type(input: HTMLInputElement, value: string): void {
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  /** The panel's «⋯», opened: each action and whether it is locked. */
  async function panelMenu(): Promise<string[]> {
    root().querySelector<HTMLButtonElement>('.panel .dots')!.click();
    await settle();
    return [...document.querySelectorAll<HTMLButtonElement>('.sr-menu button')].map(
      (b) => text(b) + (b.getAttribute('aria-disabled') === 'true' ? ' [x]' : ''),
    );
  }

  it('opens on the roots and their first level, balances as the design writes them', async () => {
    await open();
    expect(codes()).toEqual(['1', '1.1', '5', '5.1']);
    expect(text(row('1').querySelector('.bal')!)).toBe('٢٫٨٤ مليون');
    expect(row('1').getAttribute('aria-expanded')).toBe('true');
    expect(row('1.1').getAttribute('aria-expanded')).toBe('false');
    expect(row('5.1').getAttribute('aria-expanded')).toBeNull();
    expect(row('5.1').querySelector('.bal')!.classList).toContain('neg');
    expect(row('1').querySelector('.lock')).not.toBeNull();
    expect(row('5.1').querySelector('.lock')).toBeNull();
    expect(row('5.1').classList).toContain('off');
    expect(text(row('5.1'))).toContain('موقوف');
    expect(text(root().querySelector('.panel')!)).toContain('اختار حساب من الشجرة');
    expect(button('+ حساب فرعي')!.getAttribute('aria-disabled')).toBe('true');
    expect(text(root())).toContain('اختار الحساب الأب من الشجرة الأول.');
  });

  it('opens the way to the account in the URL and shows its panel', async () => {
    await open('?id=7');
    expect(codes()).toEqual(['1', '1.1', '1.1.1', '1.1.1.1', '5', '5.1']);
    expect(row('1.1.1.1').getAttribute('aria-selected')).toBe('true');
    expect(text(root().querySelector('.panel .head')!)).toBe('1.1.1.1الخزنة الرئيسيةنظامي');
    expect(all('.panel .fact').map((fact) => `${text(fact.querySelector('dt')!)}: ${text(fact.querySelector('dd')!)}`)).toEqual([
      'الرصيد: ٣١٢٬٤٠٠ ج.م',
      'النوع: مدين · أصول',
      'تحت: النقدية والبنوك',
      'نوع الحساب: خزنة',
    ]);
    expect(text(root().querySelector('.panel .note')!)).toBe('السيستم بيقيد عليه');
    const statement = all('.panel a').find((link) => text(link) === 'عرض الحركة')!;
    expect(statement.getAttribute('href')).toBe('/accounts/statement/7');
    expect(await panelMenu()).toEqual(['وقّف الحساب حساب نظامي [x]']);
  });

  it('guide lines: one per level, and a wide gold one down the chosen account’s group', async () => {
    await open('?id=7');
    expect(row('1.1.1.1').querySelectorAll('.guide').length).toBe(3);
    expect(row('1').querySelectorAll('.guide').length).toBe(0);
    expect(all('.guide.mine').length).toBe(0); // a leaf has no group of its own
    row('1.1').click();
    await serve();
    const gold = all('[role=treeitem]').filter((item) => item.querySelector('.guide.mine'));
    expect(gold.map((item) => text(item.querySelector('.code')!))).toEqual(['1.1.1', '1.1.1.1']);
  });

  it('a click chooses the account in the URL; the arrow opens a parent', async () => {
    await open();
    row('1.1').querySelector<HTMLElement>('.chev')!.click();
    await settle();
    expect(codes()).toContain('1.1.1');
    row('1.1.1').click();
    await serve();
    expect(TestBed.inject(Router).url).toBe('/accounts/chart?id=30');
    expect(text(root().querySelector('.panel h2')!)).toBe('النقدية والبنوك');
  });

  it('keys: down moves, the left arrow opens in Arabic, Enter chooses', async () => {
    await open();
    const key = async (name: string) => {
      const focused = root().querySelector<HTMLElement>('[role=treeitem][tabindex="0"]')!;
      focused.dispatchEvent(new KeyboardEvent('keydown', { key: name, bubbles: true }));
      await settle();
    };
    await key('ArrowDown');
    expect(row('1.1').getAttribute('tabindex')).toBe('0');
    await key('ArrowLeft');
    expect(codes()).toContain('1.1.1');
    await key('ArrowRight');
    expect(codes()).not.toContain('1.1.1');
    await key('Enter');
    await serve();
    expect(TestBed.inject(Router).url).toBe('/accounts/chart?id=10');
  });

  it('searches on the server, keeps the text in the URL and opens the way to the matches', async () => {
    await open();
    const search = root().querySelector<HTMLInputElement>('sr-search input')!;
    search.value = 'خزنة';
    search.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    await settle();
    const found = [tree[0], tree[1], tree[2], tree[3]].map((item) => ({ ...item, isMatch: item.id === 7 }));
    const call = backend.expectOne((request) => request.url === '/api/accounts/tree');
    expect(call.request.params.get('search')).toBe('خزنة');
    call.flush(ok(found));
    await settle();
    expect(TestBed.inject(Router).url).toBe('/accounts/chart?q=%D8%AE%D8%B2%D9%86%D8%A9');
    expect(codes()).toEqual(['1', '1.1', '1.1.1', '1.1.1.1']);
    expect(row('1').classList).toContain('dim');
    expect(row('1.1.1.1').classList).not.toContain('dim');
  });

  it('adds a bank under «النقدية والبنوك» (D116, D117) and chooses it', async () => {
    details[30] = detail(30, { allowsCashOrBank: true });
    await open('?id=30');
    const toast = vi.spyOn(TestBed.inject(ToastService), 'success');
    button('+ حساب فرعي')!.click();
    await settle();
    const dialog = document.querySelector<HTMLElement>('sr-new-account-modal')!;
    expect(text(dialog)).toContain('تحت: 1.1.1 · النقدية والبنوك');
    type(dialog.querySelector<HTMLInputElement>('input')!, ' البنك الأهلي · جاري ');
    [...dialog.querySelectorAll<HTMLButtonElement>('sr-seg button')].find((b) => text(b) === 'بنك')!.click();
    dialog.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await settle();
    const call = backend.expectOne((request) => request.method === 'POST' && request.url === '/api/accounts');
    expect(call.request.body).toEqual({ nameAr: 'البنك الأهلي · جاري', nameEn: null, parentId: 30, kind: 'Bank' });
    details[60] = { ...detail(7), id: 60, code: '1.1.1.2', name: 'البنك الأهلي · جاري', kind: 'Bank' };
    call.flush(ok({ id: 60, code: '1.1.1.2' }));
    await serve([...tree, account(60, 30, '1.1.1.2', 'البنك الأهلي · جاري', { isLeaf: true, kind: 'Bank', isSystem: false })]);
    expect(TestBed.inject(Router).url).toBe('/accounts/chart?id=60');
    expect(codes()).toContain('1.1.1.2');
    expect(toast).toHaveBeenCalledWith('الحساب 1.1.1.2 اتعمل.');
  });

  it('a normal parent: no kind question, and a taken name shows under the field', async () => {
    await open('?id=5');
    button('+ حساب فرعي')!.click();
    await settle();
    const dialog = document.querySelector<HTMLElement>('sr-new-account-modal')!;
    expect(dialog.querySelector('sr-seg')).toBeNull();
    type(dialog.querySelector<HTMLInputElement>('input')!, 'إيجارات');
    dialog.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await settle();
    const call = backend.expectOne((request) => request.method === 'POST' && request.url === '/api/accounts');
    expect(call.request.body).toEqual({ nameAr: 'إيجارات', nameEn: null, parentId: 5 });
    call.flush(...refusal(409, 'Account.NameTaken', 'فيه حساب بنفس الاسم'));
    await settle();
    expect(text(dialog.querySelector('.errt')!)).toBe('فيه حساب بنفس الاسم');
  });

  it('locks «+ حساب فرعي» with the server’s reason', async () => {
    details[10] = detail(10, { canAddChild: false, addChildBlockedReason: 'الحساب ده عليه قيود' });
    await open('?id=10');
    expect(button('+ حساب فرعي')!.getAttribute('aria-disabled')).toBe('true');
    expect(text(root())).toContain('الحساب ده عليه قيود');
  });

  it('renames an account with its two names', async () => {
    await open('?id=7');
    button('تعديل الاسم')!.click();
    await settle();
    const dialog = document.querySelector<HTMLElement>('sr-account-names-modal')!;
    const [arabic, english] = [...dialog.querySelectorAll<HTMLInputElement>('input')];
    expect(arabic.value).toBe('الخزنة الرئيسية');
    type(english, 'Main treasury');
    dialog.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await settle();
    const call = backend.expectOne((request) => request.method === 'PUT' && request.url === '/api/accounts/7');
    expect(call.request.body).toEqual({ nameAr: 'الخزنة الرئيسية', nameEn: 'Main treasury' });
    call.flush(ok({ id: 7 }));
    await serve();
    expect(document.querySelector('sr-account-names-modal')).toBeNull();
  });

  it('a party’s account is renamed from its profile', async () => {
    details[7] = detail(7, { linkedParty: { kind: 'Customer', id: 'c-1', name: 'الحاج سيد' } });
    await open('?id=7');
    expect(button('تعديل الاسم')!.getAttribute('aria-disabled')).toBe('true');
    expect(text(root())).toContain('الحساب ده بتاع الحاج سيد، فاسمه بيتغير من ملفه.');
    expect(text(root().querySelector('.panel')!)).toContain('حساب العميل: الحاج سيد');
    expect(root().querySelector('.panel dd a')).toBeNull(); // no customers permission
  });

  it('a customer’s account opens their file', async () => {
    held.add('Sales.Customers.View');
    details[7] = detail(7, { linkedParty: { kind: 'Customer', id: '12', name: 'الحاج سيد' } });
    await open('?id=7');
    expect(root().querySelector('.panel dd a')!.getAttribute('href')).toBe('/sales/customers/12');
  });

  it('a supplier’s account opens their file', async () => {
    held.add('Purchases.Suppliers.View');
    details[7] = detail(7, { linkedParty: { kind: 'Supplier', id: '12', name: 'الحاج سيد' } });
    await open('?id=7');
    expect(root().querySelector('.panel dd a')!.getAttribute('href')).toBe('/purchases/suppliers/12');
  });

  it('asks before stopping an account (D115), and restarts a stopped one without asking', async () => {
    await open('?id=51');
    expect(await panelMenu()).toEqual(['رجّع الحساب']);
    document.querySelector<HTMLButtonElement>('.sr-menu button')!.click();
    await settle();
    expect(confirm.ask).not.toHaveBeenCalled();
    details[51] = detail(51, { isActive: true, canActivate: false, canDeactivate: true });
    backend.expectOne('/api/accounts/51/activate').flush(ok({ id: 51 }));
    await serve();

    confirm.ask.mockResolvedValue(true);
    expect(await panelMenu()).toEqual(['وقّف الحساب']);
    document.querySelector<HTMLButtonElement>('.sr-menu button')!.click();
    await settle();
    expect(confirm.ask).toHaveBeenCalledOnce();
    backend.expectOne('/api/accounts/51/deactivate').flush(ok({ id: 51 }));
    await serve();
  });

  it('shows only what the user may do', async () => {
    held.clear();
    held.add('Accounting.Accounts.View');
    await open('?id=7');
    expect(button('+ حساب فرعي')).toBeUndefined();
    expect(button('تعديل الاسم')).toBeUndefined();
    expect(button('تصدير Excel / PDF')).toBeUndefined();
    expect(root().querySelector('.panel .dots')).toBeNull();
  });

  it('exports the whole tree without a scope choice', async () => {
    await open();
    button('تصدير Excel / PDF')!.click();
    await settle();
    const dialog = document.querySelector<HTMLElement>('sr-export-dialog')!;
    expect(text(dialog.querySelector('h2')!)).toBe('تصدير شجرة الحسابات');
    expect(dialog.querySelector('input[type=radio]')).toBeNull();
    expect([...dialog.querySelectorAll('.columns label')].map(text)).toEqual(['الكود', 'الحساب', 'النوع', 'الرصيد', 'شغال']);
  });
});
