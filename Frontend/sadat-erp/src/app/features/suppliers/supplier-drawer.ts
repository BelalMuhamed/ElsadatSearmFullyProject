import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, TreeValidationResult, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { filter, firstValueFrom, merge } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { isMobileOrLandline, normalizePhone } from '../../shared/text/phone';
import { Button, ConfirmService, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, ToastService } from '../../shared/ui';
import { supplierRules, toSupplierForm, toSaveSupplier } from './supplier-form';
import { SupplierDetails, SupplierErrors, SupplierPhoneOwner } from './suppliers.models';
import { SuppliersService } from './suppliers.service';

/** The supplier to edit; none = a new one. */
export interface SupplierDrawerData {
  readonly supplier?: SupplierDetails;
}

/** The answer about one phone, kept with the number it is about. */
interface CheckedPhone {
  readonly phone: string;
  readonly owner: SupplierPhoneOwner;
}

/**
 * Screen 28's side panel: adds a supplier or edits one. Leaving the phone asks who already has it and
 * offers their file (in a new tab, so nothing typed is lost); the server checks again on saving.
 * Closes with true when saved. Open it with `dismissible: false`: it asks before dropping what is typed.
 */
@Component({
  selector: 'sr-supplier-drawer',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Field, FormField, FormRoot, InputControl, Note, RouterLink],
  templateUrl: './supplier-drawer.html',
  styleUrl: './supplier-drawer.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SupplierDrawer {
  private readonly suppliers = inject(SuppliersService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly ref = inject<DialogRef<boolean>>(DialogRef);
  protected readonly supplier = inject<SupplierDrawerData | null>(DIALOG_DATA, { optional: true })?.supplier ?? null;

  protected readonly heading = this.supplier ? $localize`:@@supplier.editTitle:تعديل المورد` : $localize`:@@supplier.newTitle:مورد جديد`;

  private readonly start = toSupplierForm(this.supplier);
  private readonly model = signal(this.start);
  private readonly taken = signal<CheckedPhone | null>(null);
  protected readonly form = form(
    this.model,
    (path) => {
      supplierRules(path);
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

  /** The supplier who has the typed phone, to open their file. */
  protected readonly ownerId = computed(() => {
    const taken = this.taken();
    return taken && taken.phone === normalizePhone(this.model().phone) ? taken.owner.supplierId : null;
  });

  // ---- Choices -------------------------------------------------------------------------------

  private readonly regions = rxResource({ stream: () => this.suppliers.regions(this.supplier?.cityId) });
  protected readonly regionsError = computed(() => resourceError(this.regions.error()));
  protected readonly governorates = computed(() => (this.regions.hasValue() ? this.regions.value() : []));
  protected readonly cities = computed(
    () => this.governorates().find((governorate) => String(governorate.id) === this.model().governorateId)?.cities ?? [],
  );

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
        message: $localize`:@@supplier.leaveText:اللي كتبته في المورد ده هيروح.`,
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
    if (!isMobileOrLandline(phone) || phone === this.supplier?.phone || phone === this.taken()?.phone) {
      return;
    }
    try {
      const owner = await firstValueFrom(this.suppliers.phoneOwner(phone, this.supplier?.id));
      this.taken.set(owner && { phone, owner });
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
    }
  }

  private takenText(owner: SupplierPhoneOwner): string {
    return $localize`:@@customer.phoneTaken:الرقم ده متسجل قبل كده باسم «${owner.name}:name:».`;
  }

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const body = toSaveSupplier(this.model());
    try {
      await firstValueFrom<unknown>(this.supplier ? this.suppliers.update(this.supplier.id, body) : this.suppliers.add(body));
    } catch (error: unknown) {
      return this.refused(error);
    }
    this.toast.success(this.supplier ? $localize`:@@supplier.saved:اتحفظ المورد.` : $localize`:@@supplier.created:اتضاف المورد، واتعمله حساب في الشجرة.`);
    this.ref.close(true);
    return undefined;
  }

  /** The server said no: under the field it is about, else on top. */
  private async refused(error: unknown): Promise<TreeValidationResult> {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    const underPhone = { kind: 'server', message: error.message, fieldTree: this.form.phone };
    switch (error.code) {
      case SupplierErrors.phoneTaken:
        await this.checkPhone(); // whose it is, with the link to their file
        return this.taken()?.phone === normalizePhone(this.model().phone) ? undefined : underPhone;
      case SupplierErrors.phoneInvalid:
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
