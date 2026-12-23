import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormField, FormRoot, TreeValidationResult, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { filter, firstValueFrom, merge } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { resourceError } from '../../core/api/resource-error';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { isMobile, normalizePhone } from '../../shared/text/phone';
import { Button, ConfirmService, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, ToastService } from '../../shared/ui';
import { plumberRules, toPlumberForm, toSavePlumber } from './plumber-form';
import { PlumberDetails, PlumberErrors, PlumberPhoneOwner } from './plumbers.models';
import { PlumbersService } from './plumbers.service';

/** The plumber to edit; none = a new one. */
export interface PlumberDrawerData {
  readonly plumber?: PlumberDetails;
}

/** The answer about one phone, kept with the number it is about. */
interface CheckedPhone {
  readonly phone: string;
  readonly owner: PlumberPhoneOwner;
}

/**
 * The plumbers list's side panel: adds a plumber or edits one; their login, if they have one, changes with them. Leaving the phone asks who already has it and
 * offers their file (in a new tab, so nothing typed is lost); the server checks again on saving.
 * Closes with the plumber's id when saved. Open it with `dismissible: false`: it asks before dropping what is typed.
 */
@Component({
  selector: 'sr-plumber-drawer',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Field, FormField, FormRoot, InputControl, Note, RouterLink],
  templateUrl: './plumber-drawer.html',
  styleUrl: './plumber-drawer.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlumberDrawer {
  private readonly plumbers = inject(PlumbersService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);
  private readonly ref = inject<DialogRef<number>>(DialogRef);
  protected readonly plumber = inject<PlumberDrawerData | null>(DIALOG_DATA, { optional: true })?.plumber ?? null;

  protected readonly heading = this.plumber ? $localize`:@@plumber.editTitle:تعديل السبّاك` : $localize`:@@plumber.newTitle:سبّاك جديد`;

  private readonly start = toPlumberForm(this.plumber);
  private readonly model = signal(this.start);
  private readonly taken = signal<CheckedPhone | null>(null);
  protected readonly form = form(
    this.model,
    (path) => {
      plumberRules(path);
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

  /** The plumber who has the typed phone, to open their file. */
  protected readonly ownerId = computed(() => {
    const taken = this.taken();
    return taken && taken.phone === normalizePhone(this.model().phone) ? taken.owner.plumberId : null;
  });

  // ---- Choices -------------------------------------------------------------------------------

  private readonly regions = rxResource({ stream: () => this.plumbers.regions(this.plumber?.cityId) });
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
        message: $localize`:@@plumber.leaveText:اللي كتبته في السبّاك ده هيروح.`,
        confirmLabel: $localize`:@@product.leaveConfirm:اقفل من غير حفظ`,
        cancelLabel: $localize`:@@unsaved.stay:كمّل تعديل`,
        danger: true,
      }))
    ) {
      return;
    }
    this.ref.close();
  };

  /** Another governorate: its cities are others. */
  protected governoratePicked(): void {
    this.form.cityId().value.set('');
  }

  /** After leaving the phone: says at once when somebody has it. A failed check says nothing; saving checks again. */
  protected async checkPhone(): Promise<void> {
    const phone = normalizePhone(this.model().phone);
    if (!isMobile(phone) || phone === this.plumber?.phone || phone === this.taken()?.phone) {
      return;
    }
    try {
      const owner = await firstValueFrom(this.plumbers.phoneOwner(phone, this.plumber?.id));
      this.taken.set(owner && { phone, owner });
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
    }
  }

  private takenText(owner: PlumberPhoneOwner): string {
    return $localize`:@@customer.phoneTaken:الرقم ده متسجل قبل كده باسم «${owner.name}:name:».`;
  }

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const body = toSavePlumber(this.model());
    let id: number;
    try {
      if (this.plumber) {
        id = this.plumber.id;
        await firstValueFrom(this.plumbers.update(id, body));
      } else {
        id = await firstValueFrom(this.plumbers.add(body));
      }
    } catch (error: unknown) {
      return this.refused(error);
    }
    this.toast.success(this.plumber ? $localize`:@@plumber.saved:اتحفظ السبّاك.` : $localize`:@@plumber.created:اتضاف السبّاك من غير حساب. «اعمله حساب» في ملفه.`);
    this.ref.close(id);
    return undefined;
  }

  /** The server said no: under the field it is about, else on top. */
  private async refused(error: unknown): Promise<TreeValidationResult> {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    const underPhone = { kind: 'server', message: error.message, fieldTree: this.form.phone };
    switch (error.code) {
      case PlumberErrors.phoneTaken:
        await this.checkPhone(); // whose it is, with the link to their file
        return this.taken()?.phone === normalizePhone(this.model().phone) ? undefined : underPhone;
      case PlumberErrors.phoneInUse:
      case PlumberErrors.phoneInvalid:
        return underPhone;
      case PlumberErrors.licenseTaken:
        return { kind: 'server', message: error.message, fieldTree: this.form.licenseNumber };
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
