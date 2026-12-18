import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal, viewChild } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { saveFile } from '../../core/api/api-client';
import { ApiError } from '../../core/api/api.models';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { ExportButton } from '../../shared/export';
import { HasUnsavedChanges } from '../../shared/forms/unsaved-changes';
import { createListQuery } from '../../shared/list/list-query';
import { SrNumberPipe } from '../../shared/pipes/format.pipes';
import { ProductThumb } from '../../shared/products/product-thumb';
import { countProducts } from '../../shared/text/counts';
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
  RowKey,
  Search,
  TabItem,
  Table,
  TableColumn,
  Tabs,
  ToastService,
} from '../../shared/ui';
import { ProductActions } from './product-actions';
import { ProductCategories } from './product-categories';
import { ProductListItem } from './products.models';
import { ProductsService } from './products.service';

type ProductsTab = 'products' | 'categories';
type ImportAction = 'import' | 'template';
type RowAction = 'edit' | 'stop' | 'restart';

/** Decimals shown in a quantity (D124). */
const QUANTITY_DECIMALS = 3;

/**
 * Screen 31 — the products and, on a second tab (`?tab=categories`), their categories (M4-S5).
 * The search, filters and page live in the URL (D58). A name opens the product file (screen 32).
 */
@Component({
  selector: 'sr-products-page',
  imports: [
    Button,
    CellDef,
    Chip,
    ExportButton,
    FilterBar,
    FilterSelect,
    MenuButton,
    PageHeader,
    ProductCategories,
    ProductThumb,
    RouterLink,
    Search,
    SrNumberPipe,
    Table,
    Tabs,
  ],
  templateUrl: './products-page.html',
  styleUrl: './products-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductsPage implements HasUnsavedChanges {
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly service = inject(ProductsService);
  private readonly actions = inject(ProductActions);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);

  /** The open tab, from the URL's query. */
  readonly tab = input<string>();

  protected readonly list = createListQuery<ProductListItem>({ path: 'products', filters: ['search', 'categoryId', 'isActive'] });

  protected readonly title = $localize`:@@nav.stores.products:المنتجات`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.stores:المخازن` }, { label: this.title }];
  protected readonly quantityDecimals = QUANTITY_DECIMALS;

  protected readonly canCreate = computed(() => this.auth.can(InventoryPermissions.productsCreate));
  protected readonly canImport = computed(() => this.auth.can(InventoryPermissions.productsImport));
  protected readonly canExport = computed(() => this.auth.can(InventoryPermissions.productsExport));
  protected readonly canUpdate = computed(() => this.auth.can(InventoryPermissions.productsUpdate));

  protected readonly summary = computed(() => {
    const total = this.list.total();
    return this.open() === 'categories' || total === null ? '' : countProducts(this.language.intlLocale(), total);
  });

  protected readonly open = computed<ProductsTab>(() => (this.tab() === 'categories' ? 'categories' : 'products'));
  protected readonly tabs: readonly TabItem<ProductsTab>[] = [
    { id: 'products', label: this.title },
    { id: 'categories', label: $localize`:@@productCategories.title:التصنيفات` },
  ];
  private readonly categoriesTab = viewChild(ProductCategories);

  // Without the names the filter isn't shown; the list works the same.
  private readonly categories = rxResource({ stream: () => this.service.categories() });
  protected readonly categoryOptions = computed<readonly FilterOption[]>(() =>
    this.categories.hasValue() ? this.categories.value().map((category) => ({ value: String(category.id), label: category.name })) : [],
  );
  protected readonly statusOptions: readonly FilterOption[] = [
    { value: 'true', label: $localize`:@@users.active:نشط` },
    { value: 'false', label: $localize`:@@users.suspendedStatus:موقوف` },
  ];

  protected readonly picked = signal<readonly RowKey[]>([]);
  protected readonly rowName = (row: ProductListItem) => row.name;
  protected readonly columns: readonly TableColumn<ProductListItem>[] = [
    { key: 'name', header: $localize`:@@products.name:المنتج` },
    { key: 'code', header: $localize`:@@product.code:الكود`, kind: 'code', width: '120px' },
    { key: 'category', header: $localize`:@@product.category:التصنيف`, value: (row) => row.categoryName },
    { key: 'sellingPrice', header: $localize`:@@product.price:سعر البيع`, kind: 'money', width: '110px' },
    { key: 'pointsPerUnit', header: $localize`:@@products.points:النقاط`, kind: 'number', width: '90px' },
    { key: 'totalQuantity', header: $localize`:@@products.quantity:الرصيد`, kind: 'number', width: '100px' },
    { key: 'isActive', header: $localize`:@@users.status:الحالة`, width: '100px' },
    { key: 'actions', header: $localize`:@@users.actions:إجراءات`, hideHeader: true, exportable: false, width: '70px' },
  ];
  /** The file also has the English name and the minimum, which the table leaves out. */
  protected readonly exportColumns: readonly TableColumn<never>[] = [
    this.columns[1],
    this.columns[0],
    { key: 'nameEn', header: $localize`:@@accounts.nameEn:الاسم بالإنجليزي` },
    ...this.columns.slice(2, 5),
    { key: 'minStockPerWarehouse', header: $localize`:@@products.minimum:الحد الأدنى` },
    ...this.columns.slice(5, 7),
  ];

  protected readonly importItems: readonly MenuItem<ImportAction>[] = [
    { id: 'import', label: $localize`:@@products.importFile:ارفع ملف منتجات` },
    { id: 'template', label: $localize`:@@import.template:حمّل نموذج الملف` },
  ];

  protected rowActions(row: ProductListItem): readonly MenuItem<RowAction>[] {
    return [
      { id: 'edit', label: $localize`:@@regions.edit:تعديل` },
      row.isActive ? { id: 'stop', label: $localize`:@@regions.stop:وقّف` } : { id: 'restart', label: $localize`:@@regions.restart:رجّع` },
    ];
  }

  /** The other tab; the list's filters start over. */
  protected openTab(tab: ProductsTab): void {
    void this.router.navigate([], { queryParams: tab === 'categories' ? { tab } : {} });
  }

  protected async add(): Promise<void> {
    if (await this.actions.add()) {
      this.reload();
    }
  }

  protected async run(action: RowAction, row: ProductListItem): Promise<void> {
    const changed = action === 'edit' ? await this.actions.edit(row.id) : await this.actions.setActive(row.id, row.name, action === 'restart');
    if (changed) {
      this.reload();
    }
  }

  protected runImport(action: ImportAction): void {
    if (action === 'import') {
      void this.router.navigate(['/stores/products/import']);
      return;
    }
    this.service.importTemplate().subscribe({
      next: (file) => saveFile(file, this.document),
      error: (error: unknown) => {
        if (!(error instanceof ApiError)) {
          throw error;
        }
        this.toast.error(error.message);
      },
    });
  }

  /** The categories changed: their names are in the filter and in the rows. */
  protected categoriesChanged(): void {
    this.categories.reload();
    this.reload();
  }

  private reload(): void {
    this.list.reload();
  }

  hasUnsavedChanges(): boolean {
    return this.categoriesTab()?.hasUnsavedChanges() ?? false;
  }
}
