import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { PermissionCatalogService } from '../../core/permissions/permission-catalog';
import { AdminPermissions } from '../../core/permissions/permission-codes';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { MatrixKey } from '../../shared/permissions/matrix-key';
import { ModulePick, PermissionMatrix } from '../../shared/permissions/permission-matrix';
import { PermissionSet, catalogPermissions, categoryStates, flipped, missingFrom, sameSet, withAll } from '../../shared/permissions/permission-set';
import { countPermissions, countUsers } from '../../shared/text/counts';
import {
  Button,
  Card,
  ConfirmService,
  Crumb,
  MenuButton,
  MenuItem,
  ModalService,
  Note,
  PageHeader,
  Search,
  Skeleton,
  State,
  ToastService,
} from '../../shared/ui';
import { CategoryDetails, CategoryListItem } from './categories.models';
import { CategoriesService } from './categories.service';
import { CategoryNamesModal } from './category-names-modal';

type CategoryAction = 'rename' | 'delete';

/** The server's answer to a save over someone else's. */
const conflictCode = 'Common.ConcurrencyConflict';

/**
 * Screen 12 — the permission categories (M1-S7): the list, and the chosen one's permissions. The
 * grid is a draft until «احفظ الفئة»; the bar under it says what saving will change and for how many
 * users. The chosen category is in the URL (`?id=`).
 */
@Component({
  selector: 'sr-categories-page',
  imports: [Button, Card, MatrixKey, MenuButton, Note, PageHeader, PermissionMatrix, RouterLink, Search, Skeleton, State],
  templateUrl: './categories-page.html',
  styleUrl: './categories-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoriesPage implements HasUnsavedChanges {
  private readonly categories = inject(CategoriesService);
  private readonly catalogs = inject(PermissionCatalogService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);

  /** The chosen category, from the URL's query. */
  readonly id = input<string>();

  protected readonly title = $localize`:@@nav.admin.categories:فئات الصلاحيات`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.admin:الإدارة` }, { label: this.title }];

  // ---- What is on the server -----------------------------------------------------------------

  private readonly listed = rxResource({ stream: () => this.categories.list() });
  protected readonly listError = computed(() => resourceError(this.listed.error()));
  protected readonly list = computed(() => (this.listed.hasValue() ? this.listed.value() : null));

  private readonly catalogLoaded = rxResource({ stream: () => this.catalogs.load() });
  protected readonly catalog = computed(() => (this.catalogLoaded.hasValue() ? this.catalogLoaded.value() : null));

  /** The one in the URL, or the first. */
  protected readonly chosen = computed<CategoryListItem | null>(() => {
    const list = this.list() ?? [];
    return list.find((item) => String(item.id) === this.id()) ?? list[0] ?? null;
  });
  private readonly chosenId = computed(() => this.chosen()?.id);

  private readonly loaded = rxResource({
    params: () => this.chosenId(),
    stream: ({ params }) => this.categories.get(params),
  });
  protected readonly error = computed(() => resourceError(this.catalogLoaded.error() ?? this.loaded.error()));
  protected readonly category = linkedSignal<CategoryDetails | null>(() => (this.loaded.hasValue() ? this.loaded.value() : null));

  // ---- What I may do -------------------------------------------------------------------------

  protected readonly canCreate = computed(() => this.auth.can(AdminPermissions.categoriesCreate));
  private readonly canUpdate = computed(() => this.auth.can(AdminPermissions.categoriesUpdate));
  private readonly canDelete = computed(() => this.auth.can(AdminPermissions.categoriesDelete));

  /** Why this category can't be changed by me; empty = it can, or I only view. The server refuses the same (D65). */
  protected readonly readOnlyReason = computed(() => {
    const category = this.category();
    const catalog = this.catalog();
    if (!category || !catalog || !this.canUpdate() || category.editable.length > 0) {
      return '';
    }
    const held = new Set(catalogPermissions(catalog).filter((permission) => this.auth.can(permission.code)).map((permission) => permission.id));
    return category.permissionIds.every((id) => held.has(id))
      ? $localize`:@@categories.own:دي الفئة اللي إنت عليها، ومحدش بيعدّل فئته بنفسه.`
      : $localize`:@@categories.unheld:الفئة دي فيها صلاحيات مش معاك إنت، فمينفعش تعدّلها.`;
  });
  protected readonly editable = computed<PermissionSet>(() => new Set(this.canUpdate() ? this.category()?.editable : []));
  protected readonly lockedReason = computed(() => {
    if (this.editable().size > 0) {
      return $localize`:@@userPermissions.unheld:مينفعش تدّي أو تشيل صلاحية مش معاك إنت`;
    }
    return this.readOnlyReason() || $localize`:@@userPermissions.viewOnly:معاك صلاحية العرض بس`;
  });

  // ---- The grid ------------------------------------------------------------------------------

  protected readonly search = signal('');
  private readonly saved = computed<PermissionSet>(() => new Set(this.category()?.permissionIds));
  /** The permissions on the screen; a fresh answer from the server replaces them. */
  private readonly draft = linkedSignal<PermissionSet>(() => this.saved());
  protected readonly dirty = computed(() => !sameSet(this.draft(), this.saved()));
  protected readonly saving = signal(false);
  protected readonly states = computed(() => {
    const catalog = this.catalog();
    return catalog ? categoryStates(catalog, this.saved(), this.draft()) : new Map();
  });

  /** «هتضيف ٤ صلاحيات وتشيل صلاحيتين». */
  protected readonly change = computed(() => {
    const locale = this.language.intlLocale();
    const added = missingFrom(this.saved(), this.draft()).length;
    const removed = missingFrom(this.draft(), this.saved()).length;
    const adding = countPermissions(locale, added);
    const removing = countPermissions(locale, removed);
    if (added && removed) {
      return $localize`:@@categories.changeBoth:هتضيف ${adding}:added: وتشيل ${removing}:removed:`;
    }
    return added ? $localize`:@@categories.changeAdd:هتضيف ${adding}:added:` : $localize`:@@categories.changeRemove:هتشيل ${removing}:removed:`;
  });
  protected readonly affected = computed(() => {
    const count = this.category()?.userCount ?? 0;
    const users = countUsers(this.language.intlLocale(), count);
    if (count === 0) {
      return $localize`:@@categories.affectsNone:مفيش حد عليها دلوقتي.`;
    }
    return count === 1
      ? $localize`:@@categories.affectsOne:ده هيأثر على ${users}:users:، وهيوصله إشعار.`
      : $localize`:@@categories.affects:ده هيأثر على ${users}:users:، وكل واحد هيوصله إشعار.`;
  });

  // ---- The rest of the page ------------------------------------------------------------------

  protected readonly saveFirst = $localize`:@@userPermissions.categoryLocked:احفظ تعديلات الصلاحيات الأول`;
  protected readonly actions = computed<readonly MenuItem<CategoryAction>[]>(() => [
    ...(this.canUpdate()
      ? [{ id: 'rename' as const, label: $localize`:@@categories.rename:عدّل الاسم والوصف`, disabledReason: this.dirty() ? this.saveFirst : this.readOnlyReason() }]
      : []),
    ...(this.canDelete()
      ? [{ id: 'delete' as const, label: $localize`:@@categories.delete:امسح الفئة`, danger: true, disabledReason: this.deleteLock() }]
      : []),
  ]);

  protected users(item: CategoryListItem): string {
    return countUsers(this.language.intlLocale(), item.userCount);
  }

  protected permissions(item: CategoryListItem): string {
    return item.permissionCount === 0
      ? $localize`:@@categories.baselineOnly:الأساسية بس`
      : countPermissions(this.language.intlLocale(), item.permissionCount);
  }

  hasUnsavedChanges(): boolean {
    return this.dirty();
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.dirty() && this.auth.user()) {
      event.preventDefault();
    }
  }

  protected reloadList(): void {
    this.listed.reload();
  }

  protected reload(): void {
    if (this.catalogLoaded.error()) {
      this.catalogLoaded.reload();
    }
    this.loaded.reload();
  }

  protected flip(id: number): void {
    if (!this.saving()) {
      this.draft.update((draft) => flipped(draft, id));
    }
  }

  protected pickModule({ ids, held }: ModulePick): void {
    if (!this.saving()) {
      this.draft.update((draft) => withAll(draft, ids, held));
    }
  }

  protected undo(): void {
    this.draft.set(this.saved());
  }

  protected async save(): Promise<void> {
    const category = this.category();
    if (!category || this.saving()) {
      return;
    }
    const { id, nameAr, nameEn, description, rowVersion } = category;
    this.saving.set(true);
    try {
      await firstValueFrom(this.categories.update(id, { nameAr, nameEn, description, permissionIds: [...this.draft()] }, rowVersion));
      await this.refresh(id);
      this.toast.success($localize`:@@categories.saved:فئة «${this.chosen()?.name}:name:» اتحفظت.`);
    } catch (error: unknown) {
      await this.failed(error);
    } finally {
      this.saving.set(false);
    }
  }

  protected run(action: CategoryAction): void {
    void (action === 'rename' ? this.rename() : this.remove());
  }

  private async rename(): Promise<void> {
    const category = this.category();
    if (!category) {
      return;
    }
    const saved = await firstValueFrom(this.modal.open<boolean, CategoryDetails>(CategoryNamesModal, { data: category }).closed);
    if (saved) {
      await this.refresh(category.id);
      this.toast.success($localize`:@@categories.renamed:بيانات الفئة اتحفظت.`);
    }
  }

  private async remove(): Promise<void> {
    const chosen = this.chosen();
    if (
      !chosen ||
      !(await this.confirm.ask({
        title: $localize`:@@categories.deleteTitle:تمسح فئة «${chosen.name}:name:»؟`,
        message: $localize`:@@categories.deleteText:مش هينفع ترجّعها. مفيش حد عليها، فمحدش صلاحياته هتتغير.`,
        confirmLabel: $localize`:@@categories.delete:امسح الفئة`,
        danger: true,
      }))
    ) {
      return;
    }
    try {
      await firstValueFrom(this.categories.remove(chosen.id));
    } catch (error: unknown) {
      await this.failed(error);
      this.listed.reload(); // someone may have been put on it meanwhile
      return;
    }
    this.toast.success($localize`:@@categories.deleted:فئة «${chosen.name}:name:» اتمسحت.`);
    await this.router.navigate([], { queryParams: { id: null }, queryParamsHandling: 'merge', replaceUrl: true });
    this.listed.reload();
  }

  /** Why the chosen category can't be deleted; empty = it can. */
  private deleteLock(): string {
    const chosen = this.chosen();
    if (this.dirty()) {
      return this.saveFirst;
    }
    if (chosen?.forNewAccounts) {
      return $localize`:@@categories.forNewAccounts:الحسابات الجديدة بتبدأ بيها`;
    }
    return chosen?.userCount
      ? $localize`:@@categories.inUse:عليها ${this.users(chosen)}:users:. انقل اللي عليها لفئة تانية الأول.`
      : '';
  }

  /** Reads the category and the list again after a change. */
  private async refresh(id: number): Promise<void> {
    this.listed.reload();
    try {
      const fresh = await firstValueFrom(this.categories.get(id));
      if (id === this.chosenId()) {
        this.category.set(fresh);
      }
    } catch {
      this.loaded.reload(); // saved, but can't be read: the page says so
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
      title: $localize`:@@categories.conflictTitle:حد تاني عدّل الفئة دي`,
      message: $localize`:@@userPermissions.conflictText:اتعدّل بعد ما فتحت الصفحة. حمّل النسخة الجديدة وعدّل عليها؛ تعديلاتك اللي متحفظتش هتروح.`,
      confirmLabel: $localize`:@@userPermissions.conflictReload:حمّل النسخة الجديدة`,
    });
    if (sure) {
      this.reload();
      this.listed.reload();
    }
  }
}
