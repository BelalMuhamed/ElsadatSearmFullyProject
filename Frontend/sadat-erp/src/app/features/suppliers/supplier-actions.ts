import { Injectable, inject } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { ConfirmService, DrawerService, ToastService } from '../../shared/ui';
import { SupplierDrawer, SupplierDrawerData } from './supplier-drawer';
import { SupplierDetails } from './suppliers.models';
import { SuppliersService } from './suppliers.service';

/** What the suppliers list and the supplier file both do. Each answers true when something changed. */
@Injectable({ providedIn: 'root' })
export class SupplierActions {
  private readonly suppliers = inject(SuppliersService);
  private readonly drawer = inject(DrawerService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  add(): Promise<boolean> {
    return this.open({});
  }

  /** Reads the supplier first, so the form never starts from an old row. */
  async edit(id: number): Promise<boolean> {
    let supplier: SupplierDetails;
    try {
      supplier = await firstValueFrom(this.suppliers.get(id));
    } catch (error: unknown) {
      return this.failed(error);
    }
    return this.open({ supplier });
  }

  /** No reason asked: a supplier has no login, they only leave the new purchase invoices. */
  async deactivate(id: number, name: string): Promise<boolean> {
    const sure = await this.confirm.ask({
      title: $localize`:@@suppliers.deactivateTitle:توقف المورد «${name}:name:»؟`,
      message: $localize`:@@suppliers.deactivateText:مش هيظهر في فاتورة شراء جديدة. كشف حسابه والدفع ليه يفضلوا شغالين.`,
      confirmLabel: $localize`:@@suppliers.deactivate:أوقف المورد`,
      danger: true,
    });
    return sure && this.done(this.suppliers.deactivate(id), $localize`:@@suppliers.deactivated:المورد «${name}:name:» اتوقف.`);
  }

  async activate(id: number, name: string): Promise<boolean> {
    const sure = await this.confirm.ask({
      title: $localize`:@@suppliers.activateTitle:ترجّع المورد «${name}:name:»؟`,
      message: $localize`:@@suppliers.activateText:هيظهر في فواتير الشراء الجديدة.`,
      confirmLabel: $localize`:@@suppliers.activate:رجّع المورد`,
    });
    return sure && this.done(this.suppliers.activate(id), $localize`:@@suppliers.activated:المورد «${name}:name:» رجع.`);
  }

  private async open(data: SupplierDrawerData): Promise<boolean> {
    const ref = this.drawer.open<boolean, SupplierDrawerData>(SupplierDrawer, { data, dismissible: false });
    return (await firstValueFrom(ref.closed)) ?? false;
  }

  private async done(call: Observable<unknown>, text: string): Promise<boolean> {
    try {
      await firstValueFrom(call);
    } catch (error: unknown) {
      return this.failed(error);
    }
    this.toast.success(text);
    return true;
  }

  private failed(error: unknown): false {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
    return false;
  }
}
