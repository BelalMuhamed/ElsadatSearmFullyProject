import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { ConfirmService, ToastService } from '../../shared/ui';
import { PurchaseInvoicesService } from './purchase-invoices.service';

/** What the invoices list and the draft's form both do. */
@Injectable({ providedIn: 'root' })
export class PurchaseDraftActions {
  private readonly invoices = inject(PurchaseInvoicesService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  /** Asks, then deletes the draft. True when it is gone. */
  async remove(id: number, supplierName: string): Promise<boolean> {
    const sure = await this.confirm.ask({
      title: $localize`:@@purchase.deleteTitle:تمسح مسودة «${supplierName}:supplier:»؟`,
      message: $localize`:@@purchase.deleteText:هتتمسح بسطورها خالص ومش هترجع. المخزون والحسابات مش هيتغير فيهم حاجة، لأنها لسه متأكدتش.`,
      confirmLabel: $localize`:@@journal.deleteConfirm:امسح المسودة`,
      danger: true,
    });
    if (!sure) {
      return false;
    }
    try {
      await firstValueFrom(this.invoices.remove(id));
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error(error.message);
      return false;
    }
    this.toast.success($localize`:@@purchase.deleted:المسودة اتمسحت.`);
    return true;
  }
}
