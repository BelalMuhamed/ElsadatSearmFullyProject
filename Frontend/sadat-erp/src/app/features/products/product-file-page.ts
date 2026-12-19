import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { SrMoneyPipe, SrNumberPipe, formatNumber } from '../../shared/pipes/format.pipes';
import { ProductThumb } from '../../shared/products/product-thumb';
import { Button, Chip, Crumb, PageHeader, Skeleton, State, formatDay } from '../../shared/ui';
import { ProductActions } from './product-actions';
import { ProductWarehouse, StockStatus } from './products.models';
import { ProductsService } from './products.service';
import { StockCardTable } from './stock-card-table';

/** A whole number above zero from the URL, or null. */
function positive(value: string | null): number | null {
  const parsed = Number(value);
  return value !== null && Number.isInteger(parsed) && parsed > 0 ? parsed : null;
}

const statusTones: Readonly<Record<StockStatus, string>> = { Out: 'bad', Critical: 'bad', Near: 'warn', Safe: 'ok' };

/**
 * Screen 32 — the product file (M4-S5): its details, a card per warehouse it is stocked in, and the
 * stock card of the picked one (`?warehouse=` in the URL, else the first). Without
 * `Inventory.Stock.View` the stock card isn't there and the cards don't open anything.
 */
@Component({
  selector: 'sr-product-file-page',
  imports: [Button, Chip, PageHeader, ProductThumb, RouterLink, Skeleton, SrMoneyPipe, SrNumberPipe, State, StockCardTable],
  templateUrl: './product-file-page.html',
  styleUrl: './product-file-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductFilePage {
  private readonly products = inject(ProductsService);
  private readonly actions = inject(ProductActions);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap, { requireSync: true });

  /** The route's `:id`. */
  readonly id = input.required<string>();
  private readonly productId = computed(() => positive(this.id()));

  private readonly loaded = rxResource({
    // No request for an id that isn't one: the page says «not found» by itself.
    params: () => this.productId() ?? undefined,
    stream: ({ params }) => this.products.get(params),
  });
  protected readonly product = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() =>
    this.productId() === null
      ? new ApiError(404, 'Product.NotFound', $localize`:@@productFile.notFound:المنتج ده مش موجود.`)
      : resourceError(this.loaded.error()),
  );

  protected readonly canUpdate = computed(() => this.auth.can(InventoryPermissions.productsUpdate));
  /** «حوّل لمخزن تاني»: the open warehouse has some of it to move. */
  protected readonly canTransfer = computed(
    () => this.auth.can(InventoryPermissions.transfersCreate) && !!this.product()?.isActive && (this.warehouse()?.quantity ?? 0) > 0,
  );
  protected readonly canSeeCard = computed(() => this.auth.can(InventoryPermissions.stockView));

  protected readonly crumbs = computed<readonly Crumb[]>(() => [
    { label: $localize`:@@nav.stores:المخازن` },
    { label: $localize`:@@nav.stores.products:المنتجات`, link: '/stores/products' },
    { label: this.product()?.name ?? $localize`:@@route.productFile:ملف المنتج` },
  ]);
  /** The name in the other language, under the main one. */
  protected readonly otherName = computed(() => {
    const product = this.product();
    if (!product?.nameEn) {
      return null;
    }
    return this.language.language === 'ar' ? product.nameEn : product.nameAr;
  });

  /** The warehouse whose stock card is open. */
  protected readonly warehouse = computed<ProductWarehouse | null>(() => {
    const warehouses = this.product()?.warehouses ?? [];
    const picked = positive(this.query().get('warehouse'));
    return warehouses.find((item) => item.warehouseId === picked) ?? warehouses[0] ?? null;
  });

  protected tone(warehouse: ProductWarehouse): string {
    return statusTones[warehouse.status];
  }

  /** «سليم · الحد ٢٠», «نفد من ١٨ أكتوبر». */
  protected statusText(warehouse: ProductWarehouse, minimum: number): string {
    const locale = this.language.intlLocale();
    if (warehouse.status === 'Out') {
      const day = formatDay(locale, warehouse.outSince, { day: 'numeric', month: 'long' });
      return day ? $localize`:@@productFile.outSince:نفد من ${day}:day:` : $localize`:@@productFile.out:نفد`;
    }
    const names: Record<Exclude<StockStatus, 'Out'>, string> = {
      Critical: $localize`:@@productFile.critical:حرج`,
      Near: $localize`:@@productFile.near:قرّب من الحد`,
      Safe: $localize`:@@productFile.safe:سليم`,
    };
    const name = names[warehouse.status];
    return minimum ? $localize`:@@productFile.statusMinimum:${name}:status: · الحد ${formatNumber(locale, minimum, 3)}:minimum:` : name;
  }

  protected async edit(): Promise<void> {
    const id = this.productId();
    if (id && (await this.actions.edit(id))) {
      this.reload();
    }
  }

  protected async setActive(active: boolean): Promise<void> {
    const product = this.product();
    if (product && (await this.actions.setActive(product.id, product.name, active))) {
      this.reload();
    }
  }

  /** Another warehouse: the same days, page 1. */
  protected pickWarehouse(warehouseId: number): void {
    void this.router.navigate([], { queryParams: { warehouse: warehouseId, page: null }, queryParamsHandling: 'merge', replaceUrl: true });
  }

  protected reload(): void {
    this.loaded.reload();
  }
}
