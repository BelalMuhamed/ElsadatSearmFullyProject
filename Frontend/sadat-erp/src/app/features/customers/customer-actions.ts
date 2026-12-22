import { Injectable, inject } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { ConfirmService, DrawerService, ToastService } from '../../shared/ui';
import { CustomerDrawer, CustomerDrawerData } from './customer-drawer';
import { CustomerDetails } from './customers.models';
import { CustomersService } from './customers.service';

/** The longest suspension reason the server takes. */
const REASON_MAX_LENGTH = 500;

/** What the customers list and the customer file both do. Each answers true when something changed. */
@Injectable({ providedIn: 'root' })
export class CustomerActions {
  private readonly customers = inject(CustomersService);
  private readonly drawer = inject(DrawerService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  add(): Promise<boolean> {
    return this.open({});
  }

  /** Reads the customer first, so the form never starts from an old row. */
  async edit(id: number): Promise<boolean> {
    let customer: CustomerDetails;
    try {
      customer = await firstValueFrom(this.customers.get(id));
    } catch (error: unknown) {
      return this.failed(error);
    }
    return this.open({ customer });
  }

  /** Suspends the customer and their login, with a written reason (D157). */
  async suspend(id: number, name: string): Promise<boolean> {
    const reason = await this.confirm.askReason({
      title: $localize`:@@customers.suspendTitle:توقف العميل «${name}:name:»؟`,
      message: $localize`:@@customers.suspendText:مش هيظهر في فاتورة جديدة، وهيطلع من التطبيق ومش هيقدر يدخل. كشف حسابه ونقاطه والتحصيل منه يفضلوا شغالين.`,
      reasonHint: $localize`:@@users.suspendHint:بيتسجل في سجل التغييرات`,
      reasonMaxLength: REASON_MAX_LENGTH,
      confirmLabel: $localize`:@@customers.suspend:أوقف العميل`,
      danger: true,
    });
    return reason !== null && this.done(this.customers.suspend(id, reason), $localize`:@@customers.suspended:العميل «${name}:name:» اتوقف.`);
  }

  async reactivate(id: number, name: string): Promise<boolean> {
    const sure = await this.confirm.ask({
      title: $localize`:@@customers.reactivateTitle:ترجّع العميل «${name}:name:»؟`,
      message: $localize`:@@customers.reactivateText:هيظهر في الفواتير الجديدة، ويقدر يدخل التطبيق بنفس كلمة المرور.`,
      confirmLabel: $localize`:@@customers.reactivate:رجّع العميل`,
    });
    return sure && this.done(this.customers.reactivate(id), $localize`:@@customers.reactivated:العميل «${name}:name:» رجع.`);
  }

  private async open(data: CustomerDrawerData): Promise<boolean> {
    const ref = this.drawer.open<boolean, CustomerDrawerData>(CustomerDrawer, { data, dismissible: false });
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
