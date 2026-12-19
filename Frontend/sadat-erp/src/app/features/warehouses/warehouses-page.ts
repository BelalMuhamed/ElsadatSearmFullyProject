import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { InventoryPermissions } from '../../core/permissions/permission-codes';
import { SrMoneyPipe, SrNumberPipe } from '../../shared/pipes/format.pipes';
import { countWarehouses, joined } from '../../shared/text/counts';
import {
  Button,
  Chip,
  Crumb,
  FilterBar,
  FilterToggle,
  MenuButton,
  MenuItem,
  ModalService,
  PageHeader,
  Skeleton,
  State,
  ToastService,
} from '../../shared/ui';
import { DeactivateModal, DeactivateModalData } from './deactivate-modal';
import { WarehouseModal, WarehouseModalData } from './warehouse-modal';
import { Warehouse } from './warehouses.models';
import { WarehousesService } from './warehouses.service';

type CardAction = 'opening' | 'deactivate' | 'activate';

/**
 * Screen 35 — a card per warehouse: its keepers, products and value (M4-S6). «⋯» has the opening
 * stock and deactivating, locked with the reason when it can't be done (D140). `?inactive=true`
 * shows the inactive ones too.
 */
@Component({
  selector: 'sr-warehouses-page',
  imports: [Button, Chip, FilterBar, FilterToggle, MenuButton, PageHeader, RouterLink, Skeleton, SrMoneyPipe, SrNumberPipe, State],
  templateUrl: './warehouses-page.html',
  styleUrl: './warehouses-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WarehousesPage {
  private readonly service = inject(WarehousesService);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  /** From the URL's query. */
  readonly inactive = input<string>();
  protected readonly withInactive = computed(() => this.inactive() === 'true');

  protected readonly title = $localize`:@@nav.stores.warehouses:المخازن`;
  protected readonly crumbs: readonly Crumb[] = [{ label: $localize`:@@nav.stores:المخازن` }, { label: this.title }];

  private readonly loaded = rxResource({ params: () => ({ inactive: this.withInactive() }), stream: ({ params }) => this.service.list(params.inactive) });
  protected readonly warehouses = computed(() => (this.loaded.hasValue() ? this.loaded.value() : null));
  protected readonly error = computed(() => resourceError(this.loaded.error()));

  protected readonly canCreate = computed(() => this.auth.can(InventoryPermissions.warehousesCreate));
  protected readonly canUpdate = computed(() => this.auth.can(InventoryPermissions.warehousesUpdate));
  protected readonly canSeeStock = computed(() => this.auth.can(InventoryPermissions.stockView));
  protected readonly canSeeCounts = computed(() => this.auth.can(InventoryPermissions.stockCountsView));
  private readonly canDeactivate = computed(() => this.auth.can(InventoryPermissions.warehousesDeactivate));

  /** «في الخدمة: ٤ مخازن · الاسم باللغتين». */
  protected readonly summary = computed(() => {
    const working = this.warehouses()?.filter((item) => item.status !== 'Inactive').length;
    return working === undefined
      ? ''
      : $localize`:@@warehouses.summary:في الخدمة: ${countWarehouses(this.language.intlLocale(), working)}:warehouses: · الاسم باللغتين`;
  });

  /** The name in the other language, under the main one. */
  protected otherName(warehouse: Warehouse): string | null {
    if (!warehouse.nameEn) {
      return null;
    }
    return this.language.language === 'ar' ? warehouse.nameEn : warehouse.nameAr;
  }

  /** «هاني وسمير». */
  protected names(warehouse: Warehouse): string {
    return joined(this.language.intlLocale(), warehouse.keepers.map(({ name }) => name));
  }

  protected actions(warehouse: Warehouse): readonly MenuItem<CardAction>[] {
    const items: MenuItem<CardAction>[] = [];
    if (warehouse.status === 'Inactive') {
      if (this.canDeactivate()) {
        items.push({ id: 'activate', label: $localize`:@@warehouses.activate:شغّله تاني` });
      }
      return items;
    }
    if (this.canUpdate()) {
      items.push({
        id: 'opening',
        label: $localize`:@@warehouses.opening:استيراد رصيد افتتاحي`,
        disabledReason: warehouse.status === 'Counting' ? $localize`:@@warehouses.openingCounting:عليه جرد شغال. استنى لما يخلص.` : '',
      });
    }
    if (this.canDeactivate()) {
      items.push({
        id: 'deactivate',
        label: $localize`:@@warehouses.deactivate:أوقف المخزن`,
        danger: true,
        disabledReason: warehouse.canDeactivate ? '' : (warehouse.deactivateBlockedReason ?? ''),
      });
    }
    return items;
  }

  protected showInactive(on: boolean): void {
    void this.router.navigate([], { queryParams: { inactive: on ? 'true' : null }, replaceUrl: true });
  }

  protected async edit(warehouse?: Warehouse): Promise<void> {
    const ref = this.modal.open<boolean, WarehouseModalData>(WarehouseModal, { data: { warehouse } });
    if (await firstValueFrom(ref.closed)) {
      this.toast.success($localize`:@@warehouses.saved:المخزن اتحفظ.`);
      this.reload();
    }
  }

  protected async run(action: CardAction, warehouse: Warehouse): Promise<void> {
    switch (action) {
      case 'opening':
        await this.router.navigate(['/stores/warehouses', warehouse.id, 'opening-stock']);
        break;
      case 'deactivate':
        await firstValueFrom(
          this.modal.open<void, DeactivateModalData>(DeactivateModal, { data: { id: warehouse.id, name: warehouse.name } }).closed,
        );
        this.reload();
        break;
      case 'activate':
        await this.activate(warehouse);
        break;
    }
  }

  protected reload(): void {
    this.loaded.reload();
  }

  private async activate(warehouse: Warehouse): Promise<void> {
    try {
      await firstValueFrom(this.service.activate(warehouse.id));
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error(error.message);
      return;
    }
    this.toast.success($localize`:@@warehouses.activated:«${warehouse.name}:name:» اشتغل تاني. هو فاضي ومن غير أمين.`);
    this.reload();
  }
}
