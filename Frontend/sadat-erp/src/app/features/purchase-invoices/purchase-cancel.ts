import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { ConfirmService, ToastService } from '../../shared/ui';
import { CANCEL_REASON_MAX } from './purchase-invoices.models';
import { PurchaseInvoicesService } from './purchase-invoices.service';

/** Cancelling a confirmed invoice (contract M6 §2.4): at once for an approver, a request for the others. */
@Injectable({ providedIn: 'root' })
export class PurchaseCancel {
  private readonly invoices = inject(PurchaseInvoicesService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  /** Asks why, then cancels. False when the user backed out; a refusal shows and still answers true, to read the invoice again. */
  async now(id: number, number: string, warehouses: string): Promise<boolean> {
    const reason = await this.confirm.askReason({
      title: $localize`:@@purchase.cancelTitle:تلغي الفاتورة ${number}:number:؟`,
      consequences: [
        $localize`:@@purchase.cancelStock:البضاعة هتخرج من ${warehouses}:warehouses:.`,
        $localize`:@@purchase.cancelEntry:هيتسجل قيد عكسي بتاريخ النهارده، والقيد الأصلي هيفضل زي ما هو.`,
        $localize`:@@purchase.cancelFinal:الفاتورة الملغاة مبترجعش مؤكدة تاني.`,
      ],
      confirmLabel: $localize`:@@purchase.cancelButton:إلغاء الفاتورة`,
      reasonMaxLength: CANCEL_REASON_MAX,
      danger: true,
    });
    if (!reason) {
      return false;
    }
    await this.send(async () => {
      const { reversalNumber } = await firstValueFrom(this.invoices.cancel(id, reason));
      return $localize`:@@purchase.cancelDone:الفاتورة ${number}:number: اتلغت، والقيد العكسي ${reversalNumber}:entry:.`;
    });
    return true;
  }

  async request(id: number, number: string): Promise<boolean> {
    const reason = await this.confirm.askReason({
      title: $localize`:@@purchase.requestTitle:تطلب إلغاء الفاتورة ${number}:number:؟`,
      message: $localize`:@@purchase.requestText:الطلب هيروح لمركز الموافقات. المخزون والحسابات مش هيتغير فيهم حاجة لحد ما يتوافق عليه.`,
      confirmLabel: $localize`:@@purchase.requestButton:اطلب إلغاء`,
      reasonMaxLength: CANCEL_REASON_MAX,
      danger: true,
    });
    if (!reason) {
      return false;
    }
    await this.send(async () => {
      await firstValueFrom(this.invoices.requestCancel(id, reason));
      return $localize`:@@purchase.requestDone:طلب إلغاء الفاتورة ${number}:number: اتبعت.`;
    });
    return true;
  }

  private async send(call: () => Promise<string>): Promise<void> {
    try {
      this.toast.success(await call());
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.toast.error(error.message);
    }
  }
}
