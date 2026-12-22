import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, TreeValidationResult, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { filter, firstValueFrom, merge } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { LanguageService } from '../../core/i18n/language.service';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { formatNumber } from '../../shared/pipes/format.pipes';
import { isMobile, normalizePhone } from '../../shared/text/phone';
import { Button, ConfirmService, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, Seg, ToastService } from '../../shared/ui';
import { customerRules, toCustomerForm, toSaveCustomer } from './customer-form';
import { CustomerDetails, CustomerErrors, PhoneOwner, customerTypes } from './customers.models';
import { CustomersService } from './customers.service';

/** The customer to edit; none = a new one. */
export interface CustomerDrawerData {
  readonly customer?: CustomerDetails;
}

/** The answer about one phone, kept with the number it is about. */
interface CheckedPhone {
  readonly phone: string;
  readonly owner: PhoneOwner;
}

/**
 * Screen 26's side panel: adds a customer or edits one. Leaving the phone asks who already has it and
 * offers their file (in a new tab, so nothing typed is lost); the server checks again on saving.
 * Closes with true when saved. Open it with `dismissible: false`: it asks before dropping what is typed.
 */
@Component({
  selector: 'sr-customer-drawer',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Field, FormField, FormRoot, InputControl, Note, RouterLink, Seg],
  templateUrl: './customer-drawer.html',
  styleUrl: './customer-drawer.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomerDrawer {
  private readonly customers = inject(CustomersService);
  private readonly language = inject(LanguageService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly ref = inject<DialogRef<boolean>>(DialogRef);
  protected readonly customer = inject<CustomerDrawerData | null>(DIALOG_DATA, { optional: true })?.customer ?? null;

  protected readonly heading = this.customer ? $localize`:@@customer.editTitle:تعديل العميل` : $localize`:@@customer.newTitle:عميل جديد`;
  protected readonly types = customerTypes;

  private readonly start = toCustomerForm(this.customer);
  private readonly model = signal(this.start);
  private readonly taken = signal<CheckedPhone | null>(null);
  protected readonly form = form(
    this.model,
    (path) => {
      customerRules(path);
      validate(path.phone, ({ value }) => {
        const taken = this.taken();
        return taken && taken.phone === normalizePhone(value()) ? { kind: 'taken', message: this.takenText(taken.owner) } : undefined;
      });
    },
    { submission: { action: () => this.save() } },
  );
  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  private readonly dirty = computed(() => JSON.stringify(this.model()) !== JSON.stringify(this.start));

  /** The customer who has the typed phone, to open their file. */
  protected readonly ownerId = computed(() => {
    const taken = this.taken();
    return taken && taken.phone === normalizePhone(this.model().phone) ? taken.owner.customerId : null;
  });

  // ---- Choices -------------------------------------------------------------------------------

  private readonly regions = rxResource({ stream: () => this.customers.regions(this.customer?.cityId) });
  protected readonly regionsError = computed(() => resourceError(this.regions.error()));
  protected readonly governorates = computed(() => (this.regions.hasValue() ? this.regions.value() : []));
  protected readonly cities = computed(
    () => this.governorates().find((governorate) => String(governorate.id) === this.model().governorateId)?.cities ?? [],
  );

  // Without them the empty boxes only say «العام».
  private readonly general = rxResource({ stream: () => this.customers.generalDiscounts() });
  protected readonly discountHints = computed(() => {
    const general = this.general.hasValue() ? this.general.value() : null;
    return [general?.first, general?.second, general?.third].map((percent) =>
      percent === undefined
        ? $localize`:@@customer.general:العام`
        : $localize`:@@customer.generalPercent:العام ${formatNumber(this.language.intlLocale(), percent)}:percent:٪`,
    );
  });

  constructor() {
    merge(this.ref.backdropClick, this.ref.keydownEvents.pipe(filter((event) => event.key === 'Escape')))
      .pipe(takeUntilDestroyed())
      .subscribe(() => void this.leave());
  }

  /** «إلغاء», ×, Esc and a click outside. */
  protected readonly leave = async (): Promise<void> => {
    if (this.form().submitting()) {
      return;
    }
    if (
      this.dirty() &&
      !(await this.confirm.ask({
        title: $localize`:@@product.leaveTitle:تقفل من غير ما تحفظ؟`,
        message: $localize`:@@customer.leaveText:اللي كتبته في العميل ده هيروح.`,
        confirmLabel: $localize`:@@product.leaveConfirm:اقفل من غير حفظ`,
        cancelLabel: $localize`:@@unsaved.stay:كمّل تعديل`,
        danger: true,
      }))
    ) {
      return;
    }
    this.ref.close(false);
  };

  /** Another governorate: its cities are others. */
  protected governoratePicked(): void {
    this.form.cityId().value.set('');
  }

  /** After leaving the phone: says at once when somebody has it. A failed check says nothing; saving checks again. */
  protected async checkPhone(): Promise<void> {
    const phone = normalizePhone(this.model().phone);
    if (!isMobile(phone) || phone === this.customer?.phone || phone === this.taken()?.phone) {
      return;
    }
    try {
      const owner = await firstValueFrom(this.customers.phoneOwner(phone, this.customer?.id));
      this.taken.set(owner && { phone, owner });
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
    }
  }

  private takenText(owner: PhoneOwner): string {
    return owner.name
      ? $localize`:@@customer.phoneTaken:الرقم ده متسجل قبل كده باسم «${owner.name}:name:».`
      : $localize`:@@customer.phoneInUse:الرقم ده متسجل لحساب تاني.`;
  }

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const body = toSaveCustomer(this.model());
    try {
      await firstValueFrom<unknown>(this.customer ? this.customers.update(this.customer.id, body) : this.customers.add(body));
    } catch (error: unknown) {
      return this.refused(error);
    }
    this.toast.success(this.savedText(body.phone));
    this.ref.close(true);
    return undefined;
  }

  private savedText(phone: string): string {
    if (!this.customer) {
      return $localize`:@@customer.created:اتضاف العميل. يدخل التطبيق بموبايله، وكلمة المرور الأولى الموبايل وبعده أول حرف من اسمه.`;
    }
    return phone === this.customer.phone
      ? $localize`:@@customer.saved:اتحفظ العميل.`
      : $localize`:@@customer.savedPhone:اتحفظ، واسم الدخول بقى الرقم الجديد.`;
  }

  /** The server said no: under the field it is about, else on top. */
  private async refused(error: unknown): Promise<TreeValidationResult> {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    const underPhone = { kind: 'server', message: error.message, fieldTree: this.form.phone };
    switch (error.code) {
      case CustomerErrors.phoneTaken:
      case CustomerErrors.phoneInUse:
        await this.checkPhone(); // whose it is, with the link to their file
        return this.taken()?.phone === normalizePhone(this.model().phone) ? undefined : underPhone;
      case CustomerErrors.phoneInvalid:
        return underPhone;
      default: {
        const fieldErrors = serverErrors(this.form, error);
        if (fieldErrors.length === 0) {
          this.error.set(error);
        }
        return fieldErrors;
      }
    }
  }
}
