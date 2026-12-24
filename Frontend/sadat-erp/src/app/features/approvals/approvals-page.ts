import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, form, maxLength, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AdminPermissions, PurchasesPermissions } from '../../core/permissions/permission-codes';
import { TopCounts } from '../../layout/topbar/top-counts.service';
import { errorOf } from '../../shared/forms/forms';
import { createListQuery } from '../../shared/list/list-query';
import { SrDatePipe, SrWhenPipe, formatNumber } from '../../shared/pipes/format.pipes';
import { SrAgoPipe } from '../../shared/text/ago';
import { countRequests } from '../../shared/text/counts';
import {
  Button,
  CellDef,
  Chip,
  ConfirmService,
  Field,
  InputControl,
  ModalService,
  Note,
  PageHeader,
  RowKey,
  RowTone,
  Seg,
  SegOption,
  TabItem,
  Table,
  TableColumn,
  TableHead,
  TableNote,
  Tabs,
  ToastService,
} from '../../shared/ui';
import { RequestModal, RequestModalData } from '../transfers/request-modal';
import { UserActions } from '../users/user-actions';
import {
  ApprovalGroup,
  ApprovalItem,
  ApprovalTypeLook,
  approvalGroups,
  approvalStatus,
  approvalType,
  approvalTypeLooks,
  reasonMaxLength,
} from './approvals.models';
import { ApprovalsService } from './approvals.service';

type View = 'Pending' | 'Decided';
type Tab = ApprovalGroup | 'all';

/** A row with what the screen says about it, worked out once. */
interface ApprovalRow extends ApprovalItem {
  readonly look: ApprovalTypeLook;
  /** The grey line: the server's details, and why the requester asks. */
  readonly about: string;
  /** The page its title opens, when I may open it. */
  readonly page: readonly string[] | null;
  /** A forgotten password is answered with a temporary password, not an approval (D94). */
  readonly isPasswordReset: boolean;
  /** Why it can't be in a bulk approve; '' = it can. */
  readonly bulkLock: string;
}

/** A request a bulk approve couldn't approve. */
interface BulkFailure {
  readonly title: string;
  readonly message: string;
}

const overdueHours = 24;

/**
 * Screen 9 — the approvals center (M1-S8): every request I decide, the oldest first, and those
 * already answered (D95). The view, the tab and the page live in the URL. A request is rejected with
 * a reason written in its row; several of one tab are approved at once (D41, D96).
 */
@Component({
  selector: 'sr-approvals-page',
  imports: [
    Button,
    CellDef,
    Chip,
    Field,
    FormField,
    FormRoot,
    InputControl,
    Note,
    PageHeader,
    RouterLink,
    Seg,
    SrAgoPipe,
    SrDatePipe,
    SrWhenPipe,
    Table,
    TableHead,
    TableNote,
    Tabs,
  ],
  templateUrl: './approvals-page.html',
  styleUrl: './approvals-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ApprovalsPage {
  private readonly approvals = inject(ApprovalsService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly counts = inject(TopCounts);
  private readonly injector = inject(Injector);
  private readonly language = inject(LanguageService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly userActions = inject(UserActions);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly title = $localize`:@@route.approvals:مركز الموافقات`;
  protected readonly approvedStatus = approvalStatus.approved;

  // ---- What is shown -------------------------------------------------------------------------

  protected readonly list = createListQuery<ApprovalItem>({ path: 'approvals', filters: ['view', 'group'] });
  private readonly summaryLoaded = rxResource({ stream: () => this.approvals.summary() });
  private readonly summary = computed(() => (this.summaryLoaded.hasValue() ? this.summaryLoaded.value() : null));

  protected readonly view = computed<View>(() => (this.list.filter('view') === 'Decided' ? 'Decided' : 'Pending'));
  protected readonly views: readonly SegOption<View>[] = [
    { value: 'Pending', label: $localize`:@@approvals.pending:مستنية` },
    { value: 'Decided', label: $localize`:@@approvals.decided:اتردّ عليها` },
  ];

  protected readonly sub = computed(() =>
    this.view() === 'Pending'
      ? $localize`:@@approvals.sub:كل حاجة مستنياك في مكان واحد · الأقدم الأول`
      : $localize`:@@approvals.subDecided:الطلبات اللي اتردّ عليها · الأحدث الأول`,
  );

  protected readonly tab = computed<Tab>(() => (this.list.filter('group') as ApprovalGroup) || 'all');
  /** Waiting: the tabs something waits in. Answered: every tab I decide. */
  protected readonly tabs = computed<readonly TabItem<Tab>[]>(() => {
    const summary = this.summary();
    const pending = this.view() === 'Pending';
    const option = (id: Tab, label: string, count: number): TabItem<Tab> => (pending ? { id, label, count: this.number(count) } : { id, label });
    const shown = approvalGroups.flatMap(({ id, value, label }) => {
      const types = summary?.byType.filter((type) => type.group === id) ?? [];
      const count = types.reduce((sum, type) => sum + type.count, 0);
      const isEmpty = pending ? count === 0 : types.length === 0;
      return isEmpty && value !== this.tab() ? [] : [option(value, label, count)];
    });
    return [option('all', $localize`:@@filter.all:الكل`, summary?.total ?? 0), ...shown];
  });

  /** «٣ طلبات عدّى عليها أكتر من ٢٤ ساعة». */
  protected readonly overdue = computed(() => {
    const count = this.summary()?.overdue ?? 0;
    if (count === 0 || this.view() === 'Decided') {
      return '';
    }
    const hours = this.number(overdueHours);
    return count === 1
      ? $localize`:@@approvals.overdueOne:طلب واحد عدّى عليه أكتر من ${hours}:hours: ساعة`
      : $localize`:@@approvals.overdue:${this.requests(count)}:requests: عدّى عليها أكتر من ${hours}:hours: ساعة`;
  });

  protected readonly emptyHeading = computed(() =>
    this.view() === 'Pending' ? $localize`:@@approvals.empty:مفيش حاجة مستنياك` : $localize`:@@approvals.noneDecided:مفيش طلبات اتردّ عليها`,
  );
  protected readonly emptyMessage = computed(() => {
    if (this.summary()?.byType.length === 0) {
      return $localize`:@@approvals.notDecider:مفيش نوع طلبات موافقته عليك دلوقتي.`;
    }
    return this.view() === 'Pending' ? $localize`:@@approvals.emptyHint:كل الطلبات اتردّ عليها. أي طلب جديد هيظهر هنا.` : '';
  });

  private readonly baseColumns: readonly TableColumn<ApprovalRow>[] = [
    { key: 'type', header: $localize`:@@approvals.type:النوع`, width: '130px' },
    { key: 'request', header: $localize`:@@approvals.request:الطلب` },
    { key: 'who', header: $localize`:@@approvals.who:مين ومن إمتى`, width: '150px' },
  ];
  private readonly pendingColumns: readonly TableColumn<ApprovalRow>[] = [
    ...this.baseColumns,
    { key: 'decide', header: $localize`:@@approvals.decide:القرار`, width: '1%' },
  ];
  private readonly decidedColumns: readonly TableColumn<ApprovalRow>[] = [
    ...this.baseColumns,
    { key: 'answer', header: $localize`:@@approvals.answer:الرد`, width: '260px' },
  ];
  protected readonly columns = computed(() => (this.view() === 'Pending' ? this.pendingColumns : this.decidedColumns));
  protected readonly rows = computed<readonly ApprovalRow[]>(() => this.list.items().map((item) => this.toRow(item)));

  protected openView(view: View | null): void {
    this.startOver();
    void this.list.setFilter('view', view === 'Decided' ? view : null);
  }

  protected openTab(tab: Tab): void {
    if (tab !== this.tab()) {
      this.startOver();
      void this.list.setFilter('group', tab === 'all' ? null : tab);
    }
  }

  protected reload(): void {
    this.list.reload();
    this.summaryLoaded.reload();
  }

  /** Another view or tab: nothing half-done stays, and the tabs' numbers agree with the new list. */
  private startOver(): void {
    this.failures.set([]);
    this.rejecting.set(null);
    this.summaryLoaded.reload();
  }

  // ---- One request ---------------------------------------------------------------------------

  /** The request being approved now: its button waits. */
  protected readonly busy = signal<number | null>(null);

  protected async approve(row: ApprovalRow): Promise<void> {
    if (row.type === approvalType.stockTransfer && row.subjectId !== null) {
      await this.reviewTransfer(row.subjectId);
      return;
    }
    await this.decide(row, () => firstValueFrom(this.approvals.approve(row.id)), $localize`:@@approvals.approved:اتوافق على الطلب.`);
  }

  /** D148: the goods and their quantities are looked at, and lowered if need be, before approving. */
  private async reviewTransfer(id: number): Promise<void> {
    const ref = this.modal.open<boolean, RequestModalData>(RequestModal, { data: { id, isMine: false } });
    this.afterDecision((await firstValueFrom(ref.closed)) ? 1 : 0);
  }

  /** D94: the forgotten password is answered here, the same way as on the users screens. */
  protected async makePassword(row: ApprovalRow): Promise<void> {
    if (row.link && (await this.userActions.showTemporaryPassword({ id: row.link.id, fullName: row.link.name }))) {
      this.afterDecision(1);
    }
  }

  // ---- Rejecting -----------------------------------------------------------------------------

  protected readonly errorOf = errorOf;
  /** The request whose reason is being written. */
  protected readonly rejecting = signal<number | null>(null);
  private readonly rejection = signal({ reason: '' });
  protected readonly form = form(
    this.rejection,
    (path) => {
      const missing = $localize`:@@approvals.reasonRequired:اكتب سبب الرفض.`;
      validate(path.reason, ({ value }) => (value().trim() ? null : { kind: 'required', message: missing }));
      maxLength(path.reason, reasonMaxLength, { message: $localize`:@@forbidden.reasonLong:السبب طويل، اختصره شوية.` });
    },
    { submission: { action: () => this.reject(), onInvalid: () => this.form.reason().focusBoundControl() } },
  );

  protected readonly toneOf = (row: ApprovalRow): RowTone => (row.id === this.rejecting() ? 'sel' : '');

  /** Who the reason reaches: nobody, when the system opened the request. */
  protected hintOf(row: ApprovalRow): string {
    return row.requestedByName
      ? $localize`:@@approvals.reaches:السبب بيوصل لـ ${row.requestedByName}:name: في إشعار`
      : $localize`:@@approvals.onlyLogged:صاحب الطلب مش داخل السيستم، فالسبب بيتسجل بس ومبيوصلوش`;
  }

  protected startRejecting(row: ApprovalRow): void {
    this.rejection.set({ reason: '' });
    this.form().reset();
    this.rejecting.set(row.id);
    afterNextRender({ write: () => this.form.reason().focusBoundControl() }, { injector: this.injector });
  }

  /** «تراجع»: closes the reason and gives the focus back to the row's «رفض». */
  protected backOut(row: ApprovalRow): void {
    this.rejecting.set(null);
    afterNextRender(
      { write: () => this.host.nativeElement.querySelector<HTMLElement>(`[data-reject="${row.id}"]`)?.focus() },
      { injector: this.injector },
    );
  }

  private async reject(): Promise<undefined> {
    const row = this.rows().find((item) => item.id === this.rejecting());
    const reason = this.rejection().reason.trim();
    if (row) {
      await this.decide(row, () => firstValueFrom(this.approvals.reject(row.id, reason)), $localize`:@@approvals.rejected:الطلب اترفض.`);
    }
    return undefined;
  }

  // ---- Several at once (D41, D96) ------------------------------------------------------------

  /** Only inside one tab, and when it has a request that can be approved. */
  protected readonly canPick = computed(() => this.view() === 'Pending' && this.tab() !== 'all' && this.rows().some((row) => !row.bulkLock));
  /** Picked rows; another page or a reload starts over. */
  protected readonly picked = linkedSignal<readonly ApprovalItem[], readonly RowKey[]>({ source: this.list.items, computation: () => [] });
  protected readonly pickedLabel = computed(() =>
    this.picked().length
      ? $localize`:@@approvals.picked:اخترت ${this.requests(this.picked().length)}:requests:`
      : $localize`:@@approvals.pickHint:علّم على الطلبات اللي عايز توافق عليها مرة واحدة`,
  );
  protected readonly approvingAll = signal(false);
  protected readonly failures = signal<readonly BulkFailure[]>([]);

  protected readonly bulkLockOf = (row: ApprovalRow): string => row.bulkLock;
  protected readonly nameOf = (row: ApprovalRow): string => row.title;

  protected async approvePicked(): Promise<void> {
    const rows = this.rows().filter((row) => this.picked().includes(row.id));
    const sensitive = rows.filter((row) => row.isSensitive);
    const sure = await this.confirm.ask({
      title: $localize`:@@approvals.bulkTitle:توافق على ${this.requests(rows.length)}:requests:؟`,
      message: sensitive.length ? $localize`:@@approvals.bulkSensitive:فيهم صلاحيات حساسة ▲، اتأكد منها:` : undefined,
      consequences: sensitive.map((row) => row.title),
      confirmLabel: $localize`:@@approvals.bulkApprove:وافق عليهم`,
    });
    if (!sure) {
      return;
    }
    this.failures.set([]);
    this.approvingAll.set(true);
    let approved = 0;
    try {
      for (const type of new Set(rows.map((row) => row.type))) {
        const ids = rows.filter((row) => row.type === type).map((row) => row.id);
        const results = await firstValueFrom(this.approvals.approveBulk(type, ids));
        const failed = results.filter((result) => !result.succeeded);
        approved += results.length - failed.length;
        this.failures.update((failures) => [
          ...failures,
          ...failed.map((result) => ({ title: rows.find((row) => row.id === result.id)?.title ?? '', message: result.message ?? '' })),
        ]);
      }
    } catch (error: unknown) {
      this.say(error);
    } finally {
      this.approvingAll.set(false);
    }
    if (approved > 0) {
      this.toast.success($localize`:@@approvals.bulkDone:اتوافق على ${this.requests(approved)}:requests:.`);
    }
    this.afterDecision(approved);
  }

  // ---- After a decision ----------------------------------------------------------------------

  private async decide(row: ApprovalRow, call: () => Promise<unknown>, done: string): Promise<void> {
    this.busy.set(row.id);
    this.failures.set([]);
    try {
      await call();
      this.toast.success(done);
      if (this.rejecting() === row.id) {
        this.rejecting.set(null);
      }
      this.afterDecision(1);
    } catch (error: unknown) {
      this.say(error);
      // Someone else may have answered it, or it can't be approved any more: show it as it is now.
      this.afterDecision(0);
    } finally {
      this.busy.set(null);
    }
  }

  private say(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
  }

  /** Reads everything again; when the last page has just been emptied, goes to the one before. */
  private afterDecision(answered: number): void {
    if (answered > 0 && answered >= this.rows().length && this.list.page() > 1) {
      void this.list.setPage(this.list.page() - 1);
    } else {
      this.list.reload();
    }
    this.summaryLoaded.reload();
    this.counts.refresh();
  }

  private toRow(item: ApprovalItem): ApprovalRow {
    const isPasswordReset = item.type === approvalType.passwordReset;
    const why = item.requestedById ? $localize`:@@approvals.because:السبب: «${item.reason}:reason:»` : '';
    return {
      ...item,
      look: approvalTypeLooks[item.type] ?? { label: '', tone: 'neu', approve: '' },
      about: [item.details, why].filter(Boolean).join(' · '),
      page: this.pageOf(item.link),
      isPasswordReset,
      bulkLock: isPasswordReset ? $localize`:@@approvals.noBulk:ده ملوش موافقة، بيتعمل له كلمة مرور مؤقتة` : (item.blockedReason ?? ''),
    };
  }

  /** The page a request's title opens (D78), or null: no page yet, or not allowed. */
  private pageOf(link: ApprovalItem['link']): ApprovalRow['page'] {
    if (link?.kind === 'User' && this.auth.can(AdminPermissions.userPermissionsView)) {
      return ['/admin/users', link.id];
    }
    return link?.kind === 'PurchaseInvoice' && this.auth.can(PurchasesPermissions.invoicesView) ? ['/purchases/invoices', link.id] : null;
  }

  private requests(count: number): string {
    return countRequests(this.language.intlLocale(), count);
  }

  private number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }
}
