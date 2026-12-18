import { ChangeDetectionStrategy, Component, ElementRef, Injector, afterNextRender, computed, inject, output, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { form, submit } from '@angular/forms/signals';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { NamesForm, namesSchema, toNames, toNamesForm } from '../../shared/forms/names';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import {
  Button,
  CellDef,
  Chip,
  ConfirmService,
  InputControl,
  MenuButton,
  MenuItem,
  State,
  Table,
  TableColumn,
  TableHead,
  TableNote,
  ToastService,
} from '../../shared/ui';
import { ProductCategory, ProductErrors } from './products.models';
import { ProductsService } from './products.service';

type RowAction = 'stop' | 'restart' | 'delete';

/** The id of the row being added at the end of the table. */
const NEW_ROW = -1;

/**
 * The «التصنيفات» tab of screen 31 (contract M4 §2.2): a category is added and renamed in its own
 * row (like D107); one with products can only be stopped, so it leaves the new choices and its
 * products keep it.
 */
@Component({
  selector: 'sr-product-categories',
  imports: [Button, CellDef, Chip, InputControl, MenuButton, SrNumberPipe, State, Table, TableHead, TableNote],
  templateUrl: './product-categories.html',
  styleUrl: './product-categories.scss',
  host: { '(window:beforeunload)': 'warnOnClose($event)' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductCategories implements HasUnsavedChanges {
  private readonly service = inject(ProductsService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  protected readonly title = $localize`:@@productCategories.title:التصنيفات`;
  /** Something was saved: the products show the categories' names. */
  readonly changed = output<void>();

  protected readonly canManage = computed(() => this.auth.can(InventoryPermissions.productCategoriesManage));

  protected readonly categories = rxResource({ stream: () => this.service.categories() });
  protected readonly loadError = computed(() => resourceError(this.categories.error()));

  /** The category in edit (`NEW_ROW` for a new one). */
  protected readonly editing = signal<number | null>(null);
  private readonly model = signal(toNamesForm());
  /** The row when the edit started, to tell whether anything was typed. */
  private readonly start = signal(toNamesForm());
  /** A new form per edit: a server error («name taken») left from the last edit must not stay. */
  protected readonly nameForm = signal(this.newForm());
  protected readonly rowError = signal('');
  protected readonly errorOf = errorOf;
  protected readonly saveFirstText = $localize`:@@productCategories.saveFirst:احفظ التصنيف اللي بتعدّله الأول`;

  protected readonly rows = computed<readonly ProductCategory[]>(() => {
    const list = this.categories.hasValue() ? this.categories.value() : [];
    return this.editing() === NEW_ROW ? [...list, blankCategory] : list;
  });
  protected readonly rowKey = (category: ProductCategory) => category.id;
  protected readonly rowTone = (category: ProductCategory) => (category.id === this.editing() ? ('sel' as const) : ('' as const));

  protected readonly columns: readonly TableColumn<ProductCategory>[] = [
    { key: 'nameAr', header: $localize`:@@regions.colAr:بالعربي` },
    { key: 'nameEn', header: $localize`:@@regions.colEn:بالإنجليزي` },
    { key: 'productCount', header: $localize`:@@nav.stores.products:المنتجات`, kind: 'number', width: '110px' },
    { key: 'actions', header: $localize`:@@regions.actions:إجراءات`, hideHeader: true, width: '170px' },
  ];

  protected actions(category: ProductCategory): readonly MenuItem<RowAction>[] {
    return [
      category.isActive
        ? { id: 'stop', label: $localize`:@@regions.stop:وقّف` }
        : { id: 'restart', label: $localize`:@@regions.restart:رجّع` },
      {
        id: 'delete',
        label: $localize`:@@regions.delete:امسح`,
        danger: true,
        disabledReason: category.productCount ? $localize`:@@productCategories.inUse:عليه منتجات. وقّفه بدل ما تمسحه.` : '',
      },
    ];
  }

  protected startEdit(category?: ProductCategory): void {
    this.start.set(toNamesForm(category));
    this.model.set(toNamesForm(category));
    this.nameForm.set(this.newForm());
    this.rowError.set('');
    this.editing.set(category?.id ?? NEW_ROW);
    afterNextRender(() => this.host.nativeElement.querySelector<HTMLInputElement>('tr.sel input')?.focus(), { injector: this.injector });
  }

  private newForm() {
    return form(this.model, namesSchema, { injector: this.injector });
  }

  protected typed(name: keyof NamesForm): string {
    return this.model()[name];
  }

  /** The inputs are bound by hand: in a table row an empty name is not red until «حفظ». */
  protected typeIn(name: keyof NamesForm, event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.model.update((typed) => ({ ...typed, [name]: value }));
  }

  protected cancel(): void {
    this.editing.set(null);
  }

  protected async save(): Promise<void> {
    const editing = this.editing();
    const nameForm = this.nameForm();
    if (editing === null || nameForm().submitting()) {
      return;
    }
    this.rowError.set('');
    const saved = await submit(nameForm, async () => {
      const body = toNames(this.model());
      try {
        await firstValueFrom(editing === NEW_ROW ? this.service.addCategory(body) : this.service.updateCategory(editing, body));
        return undefined;
      } catch (error: unknown) {
        if (!(error instanceof ApiError)) {
          throw error;
        }
        if (error.code === ProductErrors.categoryNameTaken) {
          return { kind: 'server', message: error.message, fieldTree: nameForm.nameAr };
        }
        const fieldErrors = serverErrors(nameForm, error);
        if (fieldErrors.length === 0) {
          this.rowError.set(error.message);
        }
        return fieldErrors;
      }
    });
    if (saved && !this.rowError()) {
      this.editing.set(null);
      this.toast.success($localize`:@@productCategories.saved:التصنيف اتحفظ.`);
      this.categories.reload();
      this.changed.emit();
    }
  }

  /** Enter saves the row, Esc leaves it. */
  protected keyInRow(event: KeyboardEvent): void {
    if (event.key === 'Enter') {
      event.preventDefault();
      void this.save();
    } else if (event.key === 'Escape') {
      event.preventDefault();
      this.cancel();
    }
  }

  protected async run(action: RowAction, category: ProductCategory): Promise<void> {
    const name = category.name;
    if (action === 'delete') {
      const sure = await this.confirm.ask({
        title: $localize`:@@productCategories.deleteTitle:تمسح تصنيف «${name}:name:»؟`,
        message: $localize`:@@productCategories.deleteText:مش هينفع ترجّعه.`,
        confirmLabel: $localize`:@@regions.delete:امسح`,
        danger: true,
      });
      if (sure && (await this.change(this.service.removeCategory(category.id)))) {
        this.toast.success($localize`:@@productCategories.deleted:تصنيف «${name}:name:» اتمسح.`);
      }
      return;
    }
    const stop = action === 'stop';
    if (
      stop &&
      !(await this.confirm.ask({
        title: $localize`:@@productCategories.stopTitle:توقف تصنيف «${name}:name:»؟`,
        message: $localize`:@@productCategories.stopText:مش هيظهر لما تضيف منتج جديد. المنتجات اللي عليه تفضل زي ما هي، وتقدر ترجّعه في أي وقت.`,
        confirmLabel: $localize`:@@regions.stop:وقّف`,
      }))
    ) {
      return;
    }
    if (await this.change(this.service.setCategoryActive(category.id, !stop))) {
      this.toast.success(stop ? $localize`:@@productCategories.stopped:تصنيف «${name}:name:» اتوقف.` : $localize`:@@productCategories.restarted:تصنيف «${name}:name:» رجع.`);
    }
  }

  /** Runs a change and reads the list again; false (with a toast) when the server refused. */
  private async change(call: Observable<unknown>): Promise<boolean> {
    try {
      await firstValueFrom(call);
      this.changed.emit();
      return true;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error(error.message);
      return false;
    } finally {
      this.categories.reload();
      this.changed.emit();
    }
  }

  hasUnsavedChanges(): boolean {
    const typed = this.model();
    const start = this.start();
    return this.editing() !== null && (typed.nameAr !== start.nameAr || typed.nameEn !== start.nameEn);
  }

  /** The browser's own question before closing the tab. */
  protected warnOnClose(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges() && this.auth.user()) {
      event.preventDefault();
    }
  }
}

/** The new row's place holder. */
const blankCategory: ProductCategory = { id: NEW_ROW, name: '', nameAr: '', nameEn: null, isActive: true, productCount: 0 };
