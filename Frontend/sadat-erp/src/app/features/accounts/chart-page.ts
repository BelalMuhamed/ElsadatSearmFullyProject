import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  signal,
  untracked,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { Observable, firstValueFrom, of } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AccountingPermissions, PurchasesPermissions, SalesPermissions } from '../../core/permissions/permission-codes';
import { ExportDialog, ExportRequest } from '../../shared/export/export-dialog';
import { formatMoney, formatNumber } from '../../shared/pipes/format.pipes';
import {
  Button,
  Chip,
  ConfirmService,
  Crumb,
  MenuButton,
  MenuItem,
  ModalService,
  PageHeader,
  Search,
  Skeleton,
  State,
  TableColumn,
  ToastService,
} from '../../shared/ui';
import { AccountModalData, AccountNamesModal, NewAccountModal } from './account-modals';
import { TreeRow, ancestorIds, startingExpanded, visibleRows } from './account-tree';
import {
  AccountDetail,
  AccountNature,
  AccountTreeItem,
  AccountType,
  CreatedAccount,
} from './accounts.models';
import { AccountsService } from './accounts.service';

/** From a million up, the tree writes «٢٫٨٤ مليون» like the design; the panel always writes the full amount. */
const MILLION = 1_000_000;

type PanelAction = 'stop' | 'restart';

/**
 * Screen 39 — the chart of accounts (M3-S4, contract M3 §2.1): the tree in code order with each
 * account's balance, and the chosen account's panel (`?id=` in the URL). The search runs on the
 * server (`?q=`) and opens the way to every match.
 */
@Component({
  selector: 'sr-chart-page',
  imports: [Button, Chip, MenuButton, PageHeader, RouterLink, Search, Skeleton, State],
  templateUrl: './chart-page.html',
  styleUrl: './chart-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChartPage {
  private readonly accounts = inject(AccountsService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  /** The chosen account, from the URL's query. */
  readonly id = input<string>();
  /** The search, from the URL's query. */
  readonly q = input<string>();

  protected readonly title = $localize`:@@nav.accounts.chart:شجرة الحسابات`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.accounts:الحسابات` },
    { label: this.title },
  ];

  protected readonly search = computed(() => (this.q() ?? '').trim());
  protected readonly chosenId = computed(() => {
    const id = Number(this.id());
    return Number.isInteger(id) && id > 0 ? id : null;
  });

  // ---- The tree ------------------------------------------------------------------------------

  protected readonly treed = rxResource({
    params: () => this.search(),
    stream: ({ params }) => this.accounts.tree(params),
  });
  protected readonly treeError = computed(() => resourceError(this.treed.error()));
  protected readonly items = computed(() => (this.treed.hasValue() ? this.treed.value() : null));

  /** Open accounts: starts with the roots and the way to the chosen one; a new list or search starts again. */
  protected readonly expanded = linkedSignal<
    readonly AccountTreeItem[] | null,
    ReadonlySet<number>
  >({
    source: () => this.items(),
    computation: (items) =>
      untracked(() => startingExpanded(items ?? [], this.chosenId(), this.search() !== '')),
  });

  protected readonly rows = computed(() => visibleRows(this.items() ?? [], this.expanded()));

  /** The row the arrow keys moved to; a new chosen account moves it there. */
  private readonly focusedId = linkedSignal(() => this.chosenId());
  /** The one row Tab lands on: the focused one while it shows, else the first. */
  protected readonly tabStop = computed(() => {
    const focused = this.focusedId();
    const rows = this.rows();
    return rows.some((row) => row.account.id === focused) ? focused : (rows[0]?.account.id ?? null);
  });

  constructor() {
    // An account chosen from outside the tree (the change log, «back») shows: open the way to it.
    effect(() => {
      const id = this.chosenId();
      const items = this.items();
      if (id !== null && items) {
        untracked(() => {
          const closed = ancestorIds(items, id).filter(
            (ancestor) => !this.expanded().has(ancestor),
          );
          if (closed.length) {
            this.expanded.update((ids) => new Set([...ids, ...closed]));
          }
        });
      }
    });
  }

  // ---- The panel -----------------------------------------------------------------------------

  /** Bumped after a change, so the panel reads the account again. */
  private readonly version = signal(0);
  protected readonly detailed = rxResource({
    params: () => ({ id: this.chosenId(), version: this.version() }),
    stream: ({ params }) => (params.id === null ? of(null) : this.accounts.detail(params.id)),
  });
  protected readonly detailError = computed(() => resourceError(this.detailed.error()));
  protected readonly detail = computed(() =>
    this.detailed.hasValue() ? this.detailed.value() : null,
  );

  // ---- What I may do -------------------------------------------------------------------------

  protected readonly canCreate = computed(() => this.auth.can(AccountingPermissions.accountsCreate));
  protected readonly canUpdate = computed(() => this.auth.can(AccountingPermissions.accountsUpdate));
  protected readonly canExport = computed(() => this.auth.can(AccountingPermissions.accountsExport));

  /** Why «+ حساب فرعي» is off (D117): nothing chosen, the panel still loading, or the server's reason. */
  protected readonly addBlocked = computed(() => {
    if (this.chosenId() === null) {
      return $localize`:@@accounts.pickParent:اختار الحساب الأب من الشجرة الأول.`;
    }
    const account = this.detail();
    if (!account) {
      return $localize`:@@accounts.waiting:استنى لما الحساب يحمّل.`;
    }
    return account.canAddChild ? '' : (account.addChildBlockedReason ?? '');
  });

  /** A party's account is renamed from its party's profile (contract M3 §2.1). */
  protected renameBlocked(account: AccountDetail): string {
    const name = account.linkedParty?.name;
    return name ? $localize`:@@accounts.renameFromParty:الحساب ده بتاع ${name}:name:، فاسمه بيتغير من ملفه.` : '';
  }

  /** The panel's «⋯» (D115): stop or restart, locked with the server's reason. */
  protected panelActions(account: AccountDetail): readonly MenuItem<PanelAction>[] {
    if (!this.canUpdate()) {
      return [];
    }
    return account.isActive
      ? [{ id: 'stop', label: $localize`:@@accounts.stop:وقّف الحساب`, disabledReason: account.canDeactivate ? '' : (account.deactivateBlockedReason ?? '') }]
      : [{ id: 'restart', label: $localize`:@@accounts.restart:رجّع الحساب`, disabledReason: account.canActivate ? '' : (account.activateBlockedReason ?? '') }];
  }

  protected readonly exportWaiting = $localize`:@@export.waiting:استنى لما القايمة تحمّل.`;

  /** The export's columns (`AccountTreeColumns` on the server). */
  private readonly exportColumns: readonly TableColumn<never>[] = [
    { key: 'code', header: $localize`:@@accounts.col.code:الكود` },
    { key: 'name', header: $localize`:@@accounts.col.name:الحساب` },
    { key: 'type', header: $localize`:@@accounts.type:النوع` },
    { key: 'balance', header: $localize`:@@accounts.balance:الرصيد` },
    { key: 'isActive', header: $localize`:@@accounts.col.active:شغال` },
  ];

  // ---- Texts ---------------------------------------------------------------------------------

  private readonly typeNames: Readonly<Record<AccountType, string>> = {
    Assets: $localize`:@@accounts.type.assets:أصول`,
    Liabilities: $localize`:@@accounts.type.liabilities:خصوم`,
    Equity: $localize`:@@accounts.type.equity:حقوق ملكية`,
    Income: $localize`:@@accounts.type.income:إيرادات`,
    Expenses: $localize`:@@accounts.type.expenses:مصروفات`,
  };
  private readonly natureNames: Readonly<Record<AccountNature, string>> = {
    Debit: $localize`:@@accounts.nature.debit:مدين`,
    Credit: $localize`:@@accounts.nature.credit:دائن`,
  };
  protected readonly kindNames = {
    Cash: $localize`:@@accounts.kind.cash:خزنة`,
    Bank: $localize`:@@accounts.kind.bank:بنك`,
  } as const;
  private readonly partyNames = {
    Customer: $localize`:@@accounts.party.customer:حساب العميل`,
    Supplier: $localize`:@@accounts.party.supplier:حساب المورد`,
    Representative: $localize`:@@accounts.party.rep:عهدة المندوب`,
  } as const;

  /** «مدين · أصول». */
  protected typeText(account: AccountDetail): string {
    return `${this.natureNames[account.nature]} · ${this.typeNames[account.type]}`;
  }

  /** «٣ · بتتعمل لوحدها» for customers, suppliers and sales-rep custody. */
  protected childrenText(account: AccountDetail): string {
    const count = formatNumber(this.language.intlLocale(), account.childCount, 0);
    return account.childrenAreAutomatic
      ? $localize`:@@accounts.childrenAutomatic:${count}:count: · بتتعمل لوحدها مع أصحابها`
      : count;
  }

  protected partyText(account: AccountDetail): string | null {
    const party = account.linkedParty;
    return party ? `${this.partyNames[party.kind]}: ${party.name}` : null;
  }

  /** The party's file, for who may see it; sales reps come with their screens. */
  protected partyLink(account: AccountDetail): readonly string[] | null {
    const party = account.linkedParty;
    switch (party?.kind) {
      case 'Customer':
        return this.auth.can(SalesPermissions.customersView) ? ['/sales/customers', party.id] : null;
      case 'Supplier':
        return this.auth.can(PurchasesPermissions.suppliersView) ? ['/purchases/suppliers', party.id] : null;
      default:
        return null;
    }
  }

  /** The tree's amount: «٣١٢٬٤٠٠», «٢٫٨٤ مليون»; a negative one keeps its minus sign. */
  protected treeBalance(value: number): string {
    const locale = this.language.intlLocale();
    if (Math.abs(value) < MILLION) {
      return formatMoney(locale, value);
    }
    const millions = formatNumber(locale, value / MILLION, 2);
    return $localize`:@@accounts.millions:${millions}:amount: مليون`;
  }

  protected fullBalance(value: number): string {
    return formatMoney(this.language.intlLocale(), value);
  }

  // ---- Actions -------------------------------------------------------------------------------

  protected reload(): void {
    this.treed.reload();
    this.version.update((value) => value + 1);
  }

  /** «+ حساب فرعي» under the chosen account (D117); the new one is chosen once made. */
  protected async addChild(): Promise<void> {
    const account = this.detail();
    if (!account || this.addBlocked()) {
      return;
    }
    const data: AccountModalData = { account };
    const created = await firstValueFrom(
      this.modal.open<CreatedAccount, AccountModalData>(NewAccountModal, { data }).closed,
    );
    if (!created) {
      return;
    }
    const code = created.code;
    this.toast.success($localize`:@@accounts.added:الحساب ${code}:code: اتعمل.`);
    this.expanded.update((ids) => new Set([...ids, account.id]));
    this.reload();
    await this.router.navigate([], { queryParams: { id: created.id, q: null }, queryParamsHandling: 'merge' });
  }

  protected async rename(account: AccountDetail): Promise<void> {
    if (this.renameBlocked(account)) {
      return;
    }
    const data: AccountModalData = { account };
    const saved = await firstValueFrom(
      this.modal.open<boolean, AccountModalData>(AccountNamesModal, { data }).closed,
    );
    if (saved) {
      this.toast.success($localize`:@@accounts.renamed:الاسم اتحفظ.`);
      this.reload();
    }
  }

  protected async runOnAccount(action: PanelAction, account: AccountDetail): Promise<void> {
    const name = account.name;
    const stop = action === 'stop';
    if (
      stop &&
      !(await this.confirm.ask({
        title: $localize`:@@accounts.stopTitle:توقف حساب «${name}:name:»؟`,
        message: $localize`:@@accounts.stopText:مش هيظهر في اختيارات القيود والسندات الجديدة، ومينفعش قيد جديد يتكتب عليه. بيفضل في الشجرة وفي كشف الحساب، وتقدر ترجّعه في أي وقت.`,
        confirmLabel: $localize`:@@accounts.stopConfirm:وقّف`,
      }))
    ) {
      return;
    }
    if (await this.change(this.accounts.setActive(account.id, !stop))) {
      this.toast.success(
        stop
          ? $localize`:@@accounts.stopped.toast:حساب «${name}:name:» اتوقف.`
          : $localize`:@@accounts.restarted.toast:حساب «${name}:name:» رجع.`,
      );
    }
  }

  /** «تصدير Excel / PDF»: the whole tree in its order (contract M3 §2.1, D59). */
  protected export(): void {
    const total = this.items()?.length ?? 0;
    const request: ExportRequest = {
      title: this.title,
      path: 'accounts/tree/export',
      fileNamePrefix: 'accounts',
      columns: this.exportColumns,
      filters: {},
      page: 1,
      pageSize: total,
      pageCount: total,
      total,
      selection: [],
      whole: true,
    };
    this.modal.open<boolean, ExportRequest>(ExportDialog, { data: request });
  }

  /** Runs a change and reads the tree and the panel again; false (with a toast) when the server refused. */
  private async change(call: Observable<unknown>): Promise<boolean> {
    try {
      await firstValueFrom(call);
      return true;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error(error.message);
      return false;
    } finally {
      this.reload();
    }
  }

  protected searchFor(text: string): void {
    void this.router.navigate([], {
      queryParams: { q: text || null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  protected choose(id: number): void {
    this.focusedId.set(id);
    if (id !== this.chosenId()) {
      void this.router.navigate([], { queryParams: { id }, queryParamsHandling: 'merge' });
    }
  }

  /** A click on the arrow opens or closes; anywhere else on the row chooses the account. */
  protected rowClick(row: TreeRow, event: MouseEvent): void {
    if ((event.target as Element).closest('.chev')) {
      this.toggle(row);
    } else {
      this.choose(row.account.id);
    }
  }

  private toggle(row: TreeRow): void {
    if (row.hasChildren) {
      this.setOpen(row.account.id, !row.expanded);
    }
  }

  protected openAll(): void {
    this.expanded.set(new Set((this.items() ?? []).map((item) => item.id)));
  }

  protected closeAll(): void {
    this.expanded.set(new Set());
  }

  /**
   * The tree's keys (WAI-ARIA tree): up/down move, Home/End jump, the inward arrow (left in
   * Arabic) opens or goes to the first sub-account, the outward one closes or goes to the parent,
   * Enter or Space chooses.
   */
  protected keyInTree(event: KeyboardEvent): void {
    const rows = this.rows();
    const index = rows.findIndex((row) => row.account.id === this.tabStop());
    if (index < 0 || !rows.length) {
      return;
    }
    const row = rows[index];
    const inward = this.language.isRtl ? 'ArrowLeft' : 'ArrowRight';
    const outward = this.language.isRtl ? 'ArrowRight' : 'ArrowLeft';
    let next: number | null = null;
    switch (event.key) {
      case 'ArrowDown':
        next = Math.min(index + 1, rows.length - 1);
        break;
      case 'ArrowUp':
        next = Math.max(index - 1, 0);
        break;
      case 'Home':
        next = 0;
        break;
      case 'End':
        next = rows.length - 1;
        break;
      case inward:
        if (row.hasChildren && !row.expanded) {
          this.setOpen(row.account.id, true);
        } else if (row.hasChildren) {
          next = index + 1;
        }
        break;
      case outward:
        if (row.hasChildren && row.expanded) {
          this.setOpen(row.account.id, false);
        } else {
          const parent = ancestorIds(this.items() ?? [], row.account.id)[0];
          const at = rows.findIndex((candidate) => candidate.account.id === parent);
          next = at >= 0 ? at : null;
        }
        break;
      case 'Enter':
      case ' ':
        this.choose(row.account.id);
        break;
      default:
        return;
    }
    event.preventDefault();
    if (next !== null && rows[next]) {
      this.focusedId.set(rows[next].account.id);
      this.focusRow();
    }
  }

  private setOpen(id: number, open: boolean): void {
    this.expanded.update((ids) => {
      const next = new Set(ids);
      if (open) {
        next.add(id);
      } else {
        next.delete(id);
      }
      return next;
    });
  }

  private focusRow(): void {
    afterNextRender(
      () =>
        this.host.nativeElement
          .querySelector<HTMLElement>('[role="treeitem"][tabindex="0"]')
          ?.focus(),
      {
        injector: this.injector,
      },
    );
  }
}
