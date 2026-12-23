import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { UserType } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AdminPermissions, LoyaltyPermissions, SalesPermissions } from '../../core/permissions/permission-codes';
import { ExportButton } from '../../shared/export';
import { createListQuery } from '../../shared/list/list-query';
import { SrNumberPipe, SrWhenPipe, formatNumber } from '../../shared/pipes/format.pipes';
import { initials } from '../../shared/text/initials';
import { userTypeLabels } from '../../shared/text/user-types';
import {
  Button,
  CellDef,
  Chip,
  Crumb,
  FilterBar,
  FilterOption,
  FilterSelect,
  MenuButton,
  MenuItem,
  PageHeader,
  Search,
  Seg,
  SegOption,
  Table,
  TableColumn,
  TableNote,
} from '../../shared/ui';
import { UserActions } from './user-actions';
import { UserListItem, UserListPage } from './users.models';
import { UsersService } from './users.service';

type UserTab = UserType | 'all';
type UserAction = 'password' | 'signOut' | 'suspend';

/** A row with what can be done to it, worked out once. */
interface UserRow extends UserListItem {
  readonly initials: string;
  readonly actions: readonly MenuItem<UserAction>[];
  /** Why «رجّع الحساب» is locked; empty = it isn't. */
  readonly reactivateLock: string;
}

/**
 * Screen 10 — users (M1-S6): every account with its permission category, its status and when it last
 * signed in. The tabs, search, filters and page live in the URL (D58).
 */
@Component({
  selector: 'sr-users-page',
  imports: [
    Button,
    CellDef,
    Chip,
    ExportButton,
    FilterBar,
    FilterSelect,
    MenuButton,
    PageHeader,
    RouterLink,
    Search,
    Seg,
    SrNumberPipe,
    SrWhenPipe,
    Table,
    TableNote,
  ],
  templateUrl: './users-page.html',
  styleUrl: './users-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UsersPage {
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly actions = inject(UserActions);
  private readonly router = inject(Router);

  protected readonly list = createListQuery<UserListItem, UserListPage>({
    path: 'users',
    filters: ['type', 'search', 'categoryId', 'status'],
  });

  protected readonly title = $localize`:@@nav.admin.users:المستخدمين`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.admin:الإدارة` }, { label: this.title }];

  protected readonly canExport = computed(() => this.auth.can(AdminPermissions.usersExport));
  protected readonly canSuspend = computed(() => this.auth.can(AdminPermissions.usersDelete));
  protected readonly canSeePermissions = computed(() => this.auth.can(AdminPermissions.userPermissionsView));
  private readonly canResetPasswords = computed(() => this.auth.can(AdminPermissions.passwordResetsApprove));

  private readonly counts = computed(() => this.list.result()?.typeCounts ?? null);

  /** «٦٨ حساب · كل واحد واخد فئة…». */
  protected readonly summary = computed(() => {
    const text = $localize`:@@users.sub:كل واحد واخد فئة، وممكن يكون ليه استثناءات`;
    const all = this.counts()?.all;
    return all === undefined ? text : $localize`:@@users.subCount:${this.number(all)}:count: حساب · ${text}:text:`;
  });

  protected readonly tab = computed<UserTab>(() => (this.list.filter('type') as UserType) || 'all');
  protected readonly tabs = computed<readonly SegOption<UserTab>[]>(() => {
    const counts = this.counts();
    const option = (value: UserTab, label: string) => {
      const count = counts?.[value];
      return { value, label: count === undefined ? label : `${label} · ${this.number(count)}` };
    };
    return [
      option('all', $localize`:@@filter.all:الكل`),
      option('Employee', $localize`:@@users.employees:موظفين`),
      option('Representative', $localize`:@@users.reps:مناديب`),
      option('Customer', $localize`:@@users.customers:عملاء`),
      option('Plumber', $localize`:@@users.plumbers:سبّاكين`),
    ];
  });

  // Without the names the filter isn't shown; the list works the same.
  private readonly categories = toSignal(inject(UsersService).categories().pipe(catchError(() => of([]))), { initialValue: [] });
  protected readonly categoryOptions = computed<readonly FilterOption[]>(() =>
    this.categories().map((category) => ({ value: String(category.id), label: category.name })),
  );
  protected readonly statusOptions: readonly FilterOption[] = [
    { value: 'Active', label: $localize`:@@users.active:نشط` },
    { value: 'Suspended', label: $localize`:@@users.suspendedStatus:موقوف` },
  ];

  protected readonly columns: readonly TableColumn<UserRow>[] = [
    { key: 'fullName', header: $localize`:@@users.name:الاسم` },
    { key: 'userType', header: $localize`:@@users.type:النوع`, value: (row) => userTypeLabels[row.userType] },
    { key: 'category', header: $localize`:@@users.category:الفئة` },
    { key: 'status', header: $localize`:@@users.status:الحالة` },
    { key: 'lastLoginAt', header: $localize`:@@users.lastLogin:آخر دخول` },
    { key: 'actions', header: $localize`:@@users.actions:إجراءات`, hideHeader: true, exportable: false },
  ];
  /** The export splits the first column in two. */
  protected readonly exportColumns: readonly TableColumn<never>[] = [
    this.columns[0],
    { key: 'login', header: $localize`:@@users.login:اسم الدخول` },
    ...this.columns.slice(1),
  ];

  protected readonly rows = computed<readonly UserRow[]>(() => this.list.items().map((user) => this.toRow(user)));

  /** D67: a new account comes from its module's form; each opens when its module is built. */
  protected readonly newUserItems = computed<readonly MenuItem<UserType>[]>(() => {
    const lock = (view: string, create: string) =>
      this.auth.can(view) && this.auth.can(create) ? '' : $localize`:@@users.newNotAllowed:مش معاك صلاحية تضيفه`;
    return [
      { id: 'Employee', label: userTypeLabels.Employee, disabledReason: $localize`:@@users.newEmployeeLater:هيشتغل مع شاشة الموظفين` },
      { id: 'Representative', label: userTypeLabels.Representative, disabledReason: $localize`:@@users.newRepLater:هيشتغل مع شاشة المناديب` },
      { id: 'Customer', label: userTypeLabels.Customer, disabledReason: lock(SalesPermissions.customersView, SalesPermissions.customersCreate) },
      { id: 'Plumber', label: userTypeLabels.Plumber, disabledReason: lock(LoyaltyPermissions.plumbersView, LoyaltyPermissions.plumbersCreate) },
    ];
  });

  /** The type's own list, with its form open. */
  protected addUser(type: UserType): void {
    const list = type === 'Customer' ? '/sales/customers' : '/loyalty/plumbers';
    void this.router.navigate([list], { queryParams: { new: 1 } });
  }

  protected openTab(tab: UserTab | null): void {
    void this.list.setFilter('type', tab === 'all' ? null : tab);
  }

  protected async run(action: UserAction, user: UserListItem): Promise<void> {
    const actions: Record<UserAction, () => Promise<boolean>> = {
      password: () => this.actions.showTemporaryPassword(user),
      signOut: () => this.actions.signOutEverywhere(user),
      suspend: () => this.actions.suspend(user),
    };
    if (await actions[action]()) {
      this.list.reload();
    }
  }

  protected async reactivate(user: UserListItem): Promise<void> {
    if (await this.actions.reactivate(user)) {
      this.list.reload();
    }
  }

  private toRow(user: UserListItem): UserRow {
    const me = this.auth.user();
    const isMe = user.id === me?.id;
    // Only an administrator touches an administrator's account (D16).
    const adminOnly = user.isSuperAdmin && !me?.isSuperAdmin ? $localize`:@@users.adminOnly:حساب مسؤول النظام بيتعدّل من مسؤول نظام بس` : '';
    const actions: MenuItem<UserAction>[] = [];
    if (this.canResetPasswords()) {
      actions.push({
        id: 'password',
        label: $localize`:@@users.tempPassword:كلمة مرور مؤقتة`,
        disabledReason: adminOnly || (isMe ? $localize`:@@users.ownPassword:كلمة مرورك بتتغير من «ملفي وتفضيلاتي»` : ''),
      });
    }
    if (this.canSuspend()) {
      actions.push(
        { id: 'signOut', label: $localize`:@@users.signOut:خروج من كل الأجهزة`, disabledReason: adminOnly },
        {
          id: 'suspend',
          label: $localize`:@@users.suspend:أوقف الحساب`,
          danger: true,
          disabledReason: adminOnly || (isMe ? $localize`:@@users.ownSuspend:مينفعش توقف حسابك` : ''),
        },
      );
    }
    return {
      ...user,
      initials: initials(user.fullName),
      actions,
      reactivateLock: user.deleted ? $localize`:@@users.deletedElsewhere:اتمسح من شاشته` : adminOnly,
    };
  }

  private number(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }
}
