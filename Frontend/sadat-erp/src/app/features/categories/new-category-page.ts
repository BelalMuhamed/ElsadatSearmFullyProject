import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, TreeValidationResult, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { PermissionCatalogService, permissionNames } from '../../core/permissions/permission-catalog';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { MatrixKey } from '../../shared/permissions/matrix-key';
import { ModulePick, PermissionMatrix } from '../../shared/permissions/permission-matrix';
import { PermissionSet, catalogPermissions, categoryStates, flipped, missingFrom, sameSet, withAll } from '../../shared/permissions/permission-set';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import { countPermissions } from '../../shared/text/counts';
import { Button, Card, ConfirmService, Crumb, Field, InputControl, Note, PageHeader, Search, Skeleton, State, ToastService } from '../../shared/ui';
import { CategoryListItem, nameTakenCode } from './categories.models';
import { CategoriesService } from './categories.service';
import { categorySchema, toForm, toNames } from './category-form';

/** Where a new category starts. */
type Start = 'empty' | 'copy';

/**
 * Screen 13 — a new permission category (M1-S7): its name, where it starts (empty, or a copy of
 * another: `?copy=`), its permissions, and a summary. Copying only fills the grid; what is saved is
 * what the grid shows.
 */
@Component({
  selector: 'sr-new-category-page',
  imports: [
    Button,
    Card,
    Field,
    FormField,
    FormRoot,
    InputControl,
    MatrixKey,
    Note,
    PageHeader,
    PermissionMatrix,
    RouterLink,
    Search,
    Skeleton,
    SrNumberPipe,
    State,
  ],
  templateUrl: './new-category-page.html',
  styleUrl: './new-category-page.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewCategoryPage implements HasUnsavedChanges {
  private readonly categories = inject(CategoriesService);
  private readonly catalogs = inject(PermissionCatalogService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** The category to copy, from the URL's query. */
  readonly copy = input<string>();

  protected readonly title = $localize`:@@route.newCategory:فئة صلاحيات جديدة`;
  protected readonly crumbs: readonly Crumb[] = [
    { label: $localize`:@@nav.admin:الإدارة` },
    { label: $localize`:@@nav.admin.categories:فئات الصلاحيات`, link: '/admin/permission-categories' },
    { label: $localize`:@@categories.newCrumb:فئة جديدة` },
  ];

  // ---- The names -----------------------------------------------------------------------------

  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  private readonly model = signal(toForm());
  protected readonly form = form(this.model, categorySchema, {
    submission: {
      action: () => this.save(),
      onInvalid: () => this.form.nameAr().focusBoundControl(), // it may be scrolled away
    },
  });

  // ---- Where it starts -----------------------------------------------------------------------

  private readonly catalogLoaded = rxResource({ stream: () => this.catalogs.load() });
  protected readonly catalog = computed(() => (this.catalogLoaded.hasValue() ? this.catalogLoaded.value() : null));
  private readonly listed = rxResource({ stream: () => this.categories.list() });
  protected readonly list = computed(() => (this.listed.hasValue() ? this.listed.value() : []));

  protected readonly start = linkedSignal<Start>(() => (this.copy() ? 'copy' : 'empty'));
  /** The category to copy: the one in the URL, else the first. */
  protected readonly sourceId = linkedSignal<number | null>(() => {
    const list = this.list();
    return (list.find((item) => String(item.id) === this.copy()) ?? list[0])?.id ?? null;
  });
  private readonly source = rxResource({
    params: () => (this.start() === 'copy' ? (this.sourceId() ?? undefined) : undefined),
    stream: ({ params }) => this.categories.get(params),
  });
  protected readonly loadError = computed(() => resourceError(this.catalogLoaded.error() ?? this.listed.error() ?? this.source.error()));
  protected readonly sourceName = computed(() =>
    this.start() === 'copy' ? (this.list().find((item) => item.id === this.sourceId())?.name ?? '') : '',
  );

  // ---- The grid ------------------------------------------------------------------------------

  /** What I may put in a category: what I hold (D65). */
  protected readonly editable = computed<PermissionSet>(
    () => {
      const catalog = this.catalog();
      const mine = catalog ? catalogPermissions(catalog).filter((permission) => !permission.isBaseline && this.auth.can(permission.code)) : [];
      return new Set(mine.map((permission) => permission.id));
    },
    { equal: sameSet },
  );
  private readonly sourceIds = computed(() => (this.start() === 'copy' && this.source.hasValue() ? this.source.value().permissionIds : []));
  /**
   * What it starts with: the copied category's permissions, but those I don't hold. Compared by what
   * is in it: reading my permissions again (every session refresh) must not reset the grid.
   */
  private readonly base = computed<PermissionSet>(() => new Set(this.sourceIds().filter((id) => this.editable().has(id))), { equal: sameSet });
  protected readonly notCopied = computed(() => this.sourceIds().length - this.base().size);

  protected readonly search = signal('');
  private readonly draft = linkedSignal<PermissionSet>(() => this.base());
  protected readonly states = computed(() => {
    const catalog = this.catalog();
    // Started empty there is nothing to compare with: everything in it is just «in the category».
    return catalog ? categoryStates(catalog, this.start() === 'copy' ? this.base() : this.draft(), this.draft()) : new Map();
  });

  // ---- The summary ---------------------------------------------------------------------------

  protected readonly summary = computed(() => {
    const added = missingFrom(this.base(), this.draft()).length;
    return { total: this.draft().size, added, kept: this.draft().size - added, removed: missingFrom(this.draft(), this.base()).length };
  });
  protected readonly total = computed(() => countPermissions(this.language.intlLocale(), this.draft().size));
  /** The sensitive ones in it, named. */
  protected readonly sensitive = computed(() => {
    const catalog = this.catalog();
    if (!catalog) {
      return [];
    }
    const names = permissionNames(catalog);
    return catalogPermissions(catalog)
      .filter((permission) => permission.isSensitive && this.draft().has(permission.id))
      .map((permission) => names.get(permission.code) ?? permission.code);
  });

  private readonly saved = signal(false);

  hasUnsavedChanges(): boolean {
    const typed = Object.values(this.model()).some((text) => text.trim());
    return !this.saved() && (typed || !sameSet(this.draft(), this.base()));
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges() && this.auth.user()) {
      event.preventDefault();
    }
  }

  protected permissions(item: CategoryListItem): string {
    return countPermissions(this.language.intlLocale(), item.permissionCount);
  }

  protected reload(): void {
    for (const resource of [this.catalogLoaded, this.listed, this.source]) {
      if (resource.error()) {
        resource.reload();
      }
    }
  }

  protected async startFrom(start: Start): Promise<void> {
    if (await this.mayStartOver()) {
      this.start.set(start);
    } else {
      this.host.nativeElement.querySelector<HTMLInputElement>(`input[value=${this.start()}]`)!.checked = true;
    }
  }

  protected async copyFrom(box: HTMLSelectElement): Promise<void> {
    if (await this.mayStartOver()) {
      this.sourceId.set(Number(box.value));
    } else {
      box.value = String(this.sourceId());
    }
  }

  protected flip(id: number): void {
    this.draft.update((draft) => flipped(draft, id));
  }

  protected pickModule({ ids, held }: ModulePick): void {
    this.draft.update((draft) => withAll(draft, ids, held));
  }

  /** Another start replaces the grid: asks first when it was changed by hand. */
  private async mayStartOver(): Promise<boolean> {
    return (
      sameSet(this.draft(), this.base()) ||
      this.confirm.ask({
        title: $localize`:@@categories.startOverTitle:تبدأ الصلاحيات من الأول؟`,
        message: $localize`:@@categories.startOverText:الصلاحيات اللي علّمتها هتتبدّل. الاسم والوصف هيفضلوا.`,
        confirmLabel: $localize`:@@categories.startOver:ابدأ من الأول`,
      })
    );
  }

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const names = toNames(this.model());
    try {
      const id = await firstValueFrom(this.categories.create({ ...names, permissionIds: [...this.draft()] }));
      this.saved.set(true);
      this.toast.success($localize`:@@categories.created:فئة «${names.nameAr}:name:» اتعملت.`);
      await this.router.navigate(['/admin/permission-categories'], { queryParams: { id } });
      return undefined;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      if (error.code === nameTakenCode) {
        return { kind: 'server', message: error.message, fieldTree: this.form.nameAr };
      }
      const fieldErrors = serverErrors(this.form, error);
      if (fieldErrors.length === 0) {
        this.error.set(error);
      }
      return fieldErrors;
    }
  }
}
