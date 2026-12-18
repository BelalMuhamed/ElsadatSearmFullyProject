import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { ConfirmService, DrawerService, ToastService } from '../../shared/ui';
import { ProductDrawer, ProductDrawerData } from './product-drawer';
import { ProductDetails } from './products.models';
import { ProductsService } from './products.service';

/** What the products list and the product file both do. Each answers true when something changed. */
@Injectable({ providedIn: 'root' })
export class ProductActions {
  private readonly products = inject(ProductsService);
  private readonly drawer = inject(DrawerService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  add(): Promise<boolean> {
    return this.open({});
  }

  /** Reads the product first, so the form never starts from an old row. */
  async edit(id: number): Promise<boolean> {
    let product: ProductDetails;
    try {
      product = await firstValueFrom(this.products.get(id));
    } catch (error: unknown) {
      return this.failed(error);
    }
    return this.open({ product });
  }

  async setActive(id: number, name: string, active: boolean): Promise<boolean> {
    if (
      !active &&
      !(await this.confirm.ask({
        title: $localize`:@@products.stopTitle:توقف المنتج «${name}:name:»؟`,
        message: $localize`:@@products.stopText:مش هيظهر في فاتورة أو تحويل جديد. رصيده وحركته يفضلوا زي ما هم، وتقدر ترجّعه في أي وقت.`,
        confirmLabel: $localize`:@@regions.stop:وقّف`,
      }))
    ) {
      return false;
    }
    try {
      await firstValueFrom(this.products.setActive(id, active));
    } catch (error: unknown) {
      return this.failed(error);
    }
    this.toast.success(
      active ? $localize`:@@products.restarted:المنتج «${name}:name:» رجع.` : $localize`:@@products.stopped:المنتج «${name}:name:» اتوقف.`,
    );
    return true;
  }

  private async open(data: ProductDrawerData): Promise<boolean> {
    const ref = this.drawer.open<boolean, ProductDrawerData>(ProductDrawer, { data, dismissible: false });
    return (await firstValueFrom(ref.closed)) ?? false;
  }

  private failed(error: unknown): false {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
    return false;
  }
}
