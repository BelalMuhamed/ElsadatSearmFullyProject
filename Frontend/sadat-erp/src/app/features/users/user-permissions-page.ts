import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { catchError, firstValueFrom, forkJoin, of } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { PermissionCatalogService } from '../../core/permissions/permission-catalog';
import { AdminPermissions } from '../../core/permissions/permission-codes';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { MatrixKey } from '../../shared/permissions/matrix-key';
import { CellState, PermissionMatrix } from '../../shared/permissions/permission-matrix';
import { flipped, missingFrom } from '../../shared/permissions/permission-set';
import { SrNumberPipe, SrWhenPipe, formatNumber } from '../../shared/pipes/format.pipes';
import { initials } from '../../shared/text/initials';
import { userTypeLabels } from '../../shared/text/user-types';
import { Button, Card, Chip, ConfirmService, Crumb, Field, InputControl, Note, PageHeader, Skeleton, State, TabItem, Tabs, ToastService } from '../../shared/ui';
import { TemporaryPassword } from './temporary-password';
import { UserActions } from './user-actions';
import { PermissionDraft, UserPermissions, sameDraft, savedDraft } from './user-permissions.models';
import { UserHistory } from './user-history';
import { UserRef } from './users.models';
import { UsersService } from './users.service';

type UserTab = 'permissions' | 'history';

/** How many changes a page of the history shows. */
const historyPageSize = 10;
/** The server's answer to a save over someone else's. */
const conflictCode = 'Common.ConcurrencyConflict';
const notFoundStatus = 404;

/**
 * Screen 11 — one user's permissions (M1-S6): the category, the grid of permissions with this
 * user's exceptions, what changed before, and a temporary password. The grid is a draft until
 * «احفظ»; the category saves by itself after a confirm (D88).
 */
@Component({
  selector: 'sr-user-permissions-page',
  imports: [
    Button,
    Card,
    Chip,
    Field,
    InputControl,
    MatrixKey,
    Note,
    PageHeader,
    PermissionMatrix,
    Skeleton,
    SrNumberPipe,
    SrWhenPipe,
    State,
    Tabs,
    TemporaryPassword,
    UserHistory,
  ],
  templateUrl: './user-permissions-page.html',
  styleUrl: './user-permissions-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class UserPermissionsPage implements HasUnsavedChanges {
  private readonly users = inject(UsersService);
  private readonly catalogs = inject(PermissionCatalogService);
  private readonly auth = inject(AuthService);
  private readonly actions = inject(UserActions);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);

  /** The user's id, from the route. */
  readonly id = input.required<string>();
  /** The tab, from the URL's query. */
  readonly tab = input<string>();

  // ---- What is on the server -----------------------------------------------------------------

  private readonly loaded = rxResource({
    params: () => this.id(),
    stream: ({ params }) => forkJoin({ data: this.users.permissions(params), catalog: this.catalogs.load() }),
  });
  protected readonly error = computed(() => resourceError(this.loaded.error()));
  protected readonly notFound = computed(() => this.error()?.status === notFoundStatus);
  protected readonly catalog = computed(() => (this.loaded.hasValue() ? this.loaded.value().catalog : null));
  protected readonly data = linkedSignal<UserPermissions | null>(() => (this.loaded.hasValue() ? this.loaded.value().data : null));

  protected readonly historyPage = signal(1);
  protected readonly historyPageSize = historyPageSize;
  private readonly historyLoaded = rxResource({
    params: () => ({ id: this.id(), page: this.historyPage() }),
    stream: ({ params }) => this.users.permissionHistory(params.id, params.page, historyPageSize),
  });
  protected readonly historyError = computed(() => resourceError(this.historyLoaded.error()));
  protected readonly history = computed(() => (this.historyLoaded.hasValue() ? this.historyLoaded.value() : null));

  // Without the list the category is shown as text.
  protected readonly categories = toSignal(
    this.auth.can(AdminPermissions.usersUpdate) ? this.users.categories().pipe(catchError(() => of([]))) : of([]),
    { initialValue: [] },
  );

  // ---- Who it is, and what I may do ----------------------------------------------------------

  protected readonly user = computed<UserRef>(() => {
    const { id, fullName } = this.data()?.user ?? { id: this.id(), fullName: '' };
    return { id, fullName };
  });
  protected readonly firstName = computed(() => this.user().fullName.split(' ')[0]);
  protected readonly initials = computed(() => initials(this.user().fullName));
  protected readonly place = computed(() => {
    const user = this.data()?.user;
    return user ? [userTypeLabels[user.userType], user.department].filter(Boolean).join(' · ') : '';
  });
  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.admin:الإدارة` },
    { label: $localize`:@@nav.admin.users:المستخدمين`, link: this.auth.can(AdminPermissions.usersView) ? '/admin/users' : undefined },
    { label: this.user().fullName },
  ]);

  private readonly isMe = computed(() => this.id() === this.auth.user()?.id);
  private readonly isAdmin = computed(() => this.auth.user()?.isSuperAdmin === true);

  /** Why nothing here can be changed; empty = it can. The server refuses the same (D16, D65). */
  protected readonly readOnlyReason = computed(() => {
    if (!this.isAdmin() && this.isMe()) {
      return $localize`:@@userPermissions.self:محدش بيعدّل صلاحياته بنفسه. لو محتاج حاجة، اطلبها من مسؤول النظام.`;
    }
    if (!this.isAdmin() && this.data()?.user.isSuperAdmin) {
      return $localize`:@@users.adminOnly:حساب مسؤول النظام بيتعدّل من مسؤول نظام بس`;
    }
    return '';
  });
  protected readonly canEdit = computed(() => !this.readOnlyReason() && this.auth.can(AdminPermissions.userPermissionsUpdate));
  protected readonly canChangeCategory = computed(
    () => !this.readOnlyReason() && this.auth.can(AdminPermissions.usersUpdate) && this.categories().length > 0,
  );
  protected readonly canResetPassword = computed(
    () => !this.isMe() && !this.readOnlyReason() && this.auth.can(AdminPermissions.passwordResetsApprove),
  );

  // ---- The grid ------------------------------------------------------------------------------

  /** The exceptions on the screen; a fresh answer from the server replaces them. */
  protected readonly draft = linkedSignal<PermissionDraft>(() => savedDraft(this.data()));
  protected readonly dirty = computed(() => !sameDraft(this.draft(), savedDraft(this.data())));
  protected readonly saving = signal(false);

  /** What the category gives, whatever the exceptions. */
  private readonly fromCategory = computed(
    () =>
      new Set(
        (this.data()?.cells ?? [])
          .filter((cell) => cell.source === 'Category' || cell.source === 'Revoked')
          .map((cell) => cell.permissionId),
      ),
  );
  protected readonly states = computed<ReadonlyMap<number, CellState>>(() => {
    const { grants, revokes } = this.draft();
    const states = new Map<number, CellState>();
    for (const cell of this.data()?.cells ?? []) {
      if (cell.source === 'Baseline') {
        states.set(cell.permissionId, 'Baseline');
      }
    }
    this.fromCategory().forEach((id) => states.set(id, revokes.has(id) ? 'Revoked' : 'Category'));
    grants.forEach((id) => states.set(id, 'Granted'));
    return states;
  });
  protected readonly editable = computed<ReadonlySet<number>>(() => new Set(this.canEdit() ? this.data()?.editable : []));
  protected readonly lockedReason = computed(() =>
    this.canEdit()
      ? $localize`:@@userPermissions.unheld:مينفعش تدّي أو تشيل صلاحية مش معاك إنت`
      : this.readOnlyReason() || $localize`:@@userPermissions.viewOnly:معاك صلاحية العرض بس`,
  );

  protected readonly summary = computed(() => {
    const fromCategory = this.data()?.summary.fromCategory ?? 0;
    const { grants, revokes } = this.draft();
    return { fromCategory, granted: grants.size, revoked: revokes.size, total: fromCategory + grants.size - revokes.size };
  });
  /**
   * What «احفظ» will give the user and take from them, whatever it comes from: taking back an added
   * permission shows here, while the summary only counts one exception less.
   */
  protected readonly pending = computed(() => {
    const draft = this.draft();
    const saved = savedDraft(this.data());
    return {
      added: missingFrom(saved.grants, draft.grants).length + missingFrom(draft.revokes, saved.revokes).length,
      removed: missingFrom(draft.grants, saved.grants).length + missingFrom(saved.revokes, draft.revokes).length,
    };
  });
  /** Some exception of mine to undo. */
  protected readonly canRestore = computed(() => {
    const { grants, revokes } = this.draft();
    return [...grants, ...revokes].some((id) => this.editable().has(id));
  });

  // ---- The rest of the page ------------------------------------------------------------------

  protected readonly section = computed<UserTab>(() => (this.tab() === 'history' ? 'history' : 'permissions'));
  protected readonly tabs = computed<readonly TabItem<UserTab>[]>(() => {
    const count = this.history()?.totalCount;
    return [
      { id: 'permissions', label: $localize`:@@users.permissions:الصلاحيات` },
      {
        id: 'history',
        label: $localize`:@@userPermissions.history:السجل`,
        ...(count ? { count: formatNumber(this.language.intlLocale(), count, 0) } : {}),
      },
    ];
  });

  protected readonly categoryLocked = $localize`:@@userPermissions.categoryLocked:احفظ تعديلات الصلاحيات الأول`;
  protected readonly nothingToSave = $localize`:@@userPermissions.nothingToSave:مفيش تعديلات`;
  protected readonly nothingToRestore = $localize`:@@userPermissions.nothingToRestore:مفيش استثناءات تقدر تشيلها`;

  /** The temporary password just made here; gone with the page. */
  protected readonly password = signal<string | null>(null);

  hasUnsavedChanges(): boolean {
    return this.dirty();
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.dirty() && this.auth.user()) {
      event.preventDefault();
    }
  }

  protected reload(): void {
    this.loaded.reload();
  }

  protected reloadHistory(): void {
    this.historyLoaded.reload();
  }

  protected open(tab: UserTab): void {
    void this.router.navigate([], { queryParams: { tab }, queryParamsHandling: 'merge', replaceUrl: true });
  }

  /** The next state of a cell: like the category ↔ an exception to it. */
  protected flip(id: number): void {
    if (this.saving()) {
      return;
    }
    const inCategory = this.fromCategory().has(id);
    this.draft.update((draft) =>
      inCategory ? { ...draft, revokes: flipped(draft.revokes, id) } : { ...draft, grants: flipped(draft.grants, id) },
    );
  }

  /** Drops every exception, but those I can't touch. Saved only by «احفظ». */
  protected restore(): void {
    const locked = (ids: ReadonlySet<number>) => new Set([...ids].filter((id) => !this.editable().has(id)));
    this.draft.update(({ grants, revokes }) => ({ grants: locked(grants), revokes: locked(revokes) }));
  }

  protected async save(): Promise<void> {
    const data = this.data();
    if (!data || this.saving()) {
      return;
    }
    const { grants, revokes } = this.draft();
    this.saving.set(true);
    try {
      this.adopt(
        await firstValueFrom(
          this.users.savePermissions(data.user.id, { grants: [...grants], revokes: [...revokes], rowVersion: data.rowVersion }),
        ),
      );
      this.toast.success($localize`:@@userPermissions.saved:صلاحيات ${this.user().fullName}:name: اتحفظت.`);
    } catch (error: unknown) {
      await this.failed(error);
    } finally {
      this.saving.set(false);
    }
  }

  /** Changes the category at once, after a confirm (D88); backing out puts the box back. */
  protected async changeCategory(box: HTMLSelectElement): Promise<void> {
    const data = this.data();
    const category = this.categories().find((candidate) => String(candidate.id) === box.value);
    if (data && category && (await this.confirmCategory(category.name))) {
      this.saving.set(true);
      try {
        this.adopt(await firstValueFrom(this.users.changeCategory(data.user.id, category.id)));
        this.toast.success($localize`:@@userPermissions.categoryChanged:فئة ${this.user().fullName}:name: بقت «${category.name}:category:».`);
      } catch (error: unknown) {
        await this.failed(error);
      } finally {
        this.saving.set(false);
      }
    }
    box.value = String(this.data()?.category?.id ?? '');
  }

  protected async makePassword(): Promise<void> {
    const password = await this.actions.makeTemporaryPassword(this.user());
    if (password !== null) {
      this.password.set(password);
      await this.refreshKeepingDraft();
    }
  }

  private confirmCategory(name: string): Promise<boolean> {
    return this.confirm.ask({
      title: $localize`:@@userPermissions.categoryTitle:تغيّر فئة ${this.user().fullName}:name: لـ «${name}:category:»؟`,
      message: $localize`:@@userPermissions.categoryText:صلاحياته هتبقى صلاحيات الفئة الجديدة من دلوقتي، وهيوصله إشعار. الاستثناءات اللي بقت زي الفئة الجديدة هتتشال.`,
      confirmLabel: $localize`:@@userPermissions.categoryConfirm:غيّر الفئة`,
    });
  }

  /** Takes a saved answer: the page, the history, and my own permissions if they are mine. */
  private adopt(data: UserPermissions): void {
    this.data.set(data);
    this.historyPage.set(1);
    this.historyLoaded.reload();
    if (this.isMe()) {
      this.auth.reloadAccess().subscribe({ error: () => undefined });
    }
  }

  /** A new password changes the user's version: the page takes it without losing what isn't saved. */
  private async refreshKeepingDraft(): Promise<void> {
    const draft = this.draft();
    const saved = savedDraft(this.data());
    const category = this.data()?.category?.id;
    try {
      const fresh = await firstValueFrom(this.users.permissions(this.id()));
      this.data.set(fresh);
      if (sameDraft(saved, savedDraft(fresh)) && category === fresh.category?.id) {
        this.draft.set(draft);
      }
    } catch {
      // Nothing is lost: the next save says the version is old and offers the new one.
    }
  }

  private async failed(error: unknown): Promise<void> {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    if (error.code !== conflictCode) {
      this.toast.error(error.message);
      return;
    }
    const sure = await this.confirm.ask({
      title: $localize`:@@userPermissions.conflictTitle:حد تاني عدّل المستخدم ده`,
      message: $localize`:@@userPermissions.conflictText:اتعدّل بعد ما فتحت الصفحة. حمّل النسخة الجديدة وعدّل عليها؛ تعديلاتك اللي متحفظتش هتروح.`,
      confirmLabel: $localize`:@@userPermissions.conflictReload:حمّل النسخة الجديدة`,
    });
    if (sure) {
      this.reload();
      this.reloadHistory();
    }
  }
}
