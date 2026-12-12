import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormField, FormRoot, TreeValidationResult, form, required, schema, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';
import { AdminPermissions } from '../../core/permissions/permission-codes';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { NamesForm, nameRules, toNames } from '../../shared/forms/names';
import { countDays } from '../../shared/text/counts';
import { Button, ConfirmService, DateInput, DialogBody, DialogFooter, DialogHeader, Field, InputControl, IsoDay, Note, daysBetween, isoDay, parseDay, today } from '../../shared/ui';
import { Holiday, LeaveErrors, LeaveLimits } from './leave-types.models';
import { LeaveTypesService } from './leave-types.service';

/** What the page passes: the holiday to edit, or the year being shown for a new one. */
export interface HolidayModalData {
  readonly holiday?: Holiday;
  readonly year: number;
}

/** How the modal ended: saved (with the first day, to show its year) or deleted. */
export type HolidayModalResult = { readonly saved: IsoDay } | { readonly deleted: true };

interface HolidayForm extends NamesForm {
  fromDate: IsoDay | null;
  toDate: IsoDay | null;
}

const holidaySchema = schema<HolidayForm>((path) => {
  nameRules(path.nameAr, path.nameEn);
  required(path.fromDate, { message: $localize`:@@holidays.fromRequired:اختار أول يوم.` });
  validate(path.toDate, ({ value, valueOf }) => {
    const from = valueOf(path.fromDate);
    const to = value();
    if (!from || !to) {
      return null;
    }
    if (to < from) {
      return { kind: 'range', message: $localize`:@@holidays.invalidRange:آخر يوم قبل أول يوم.` };
    }
    return daysBetween(from, to) > LeaveLimits.maxHolidayDays
      ? { kind: 'tooLong', message: $localize`:@@holidays.tooLong:العطلة أطول من ${LeaveLimits.maxHolidayDays}:max: يوم. راجع التواريخ.` }
      : null;
  });
});

/**
 * «+ عطلة» and a click on a holiday: the two names and the days. «لحد» empty = one day.
 * Editing a holiday also offers deleting it, for whoever may.
 */
@Component({
  selector: 'sr-holiday-modal',
  imports: [Button, DateInput, DialogBody, DialogFooter, DialogHeader, Field, FormField, FormRoot, InputControl, Note],
  template: `
    <form [formRoot]="form">
      <sr-dialog-header [heading]="heading" />
      <sr-dialog-body>
        @if (error(); as failure) {
          <sr-note tone="bad" role="alert">{{ failure.message }}</sr-note>
        }
        <sr-field i18n-label="@@holidays.nameAr" label="اسم العطلة بالعربي" required [error]="errorOf(form.nameAr)">
          <input srInput type="text" cdkFocusInitial autocomplete="off" [formField]="form.nameAr" />
        </sr-field>
        <sr-field
          i18n-label="@@regions.nameEn"
          label="الاسم بالإنجليزي"
          i18n-hint="@@regions.nameEnHint"
          hint="بيظهر في النسخة الإنجليزي. لو سبته فاضي هيظهر العربي."
          [error]="errorOf(form.nameEn)"
        >
          <input srInput type="text" dir="ltr" autocomplete="off" [formField]="form.nameEn" />
        </sr-field>
        <div class="days">
          <sr-field i18n-label="@@holidays.from" label="من" required [error]="errorOf(form.fromDate)">
            <sr-date [formField]="form.fromDate" [minDate]="firstDay" [maxDate]="lastDay" [openAt]="yearStart" />
          </sr-field>
          <sr-field i18n-label="@@holidays.to" label="لحد" [hint]="toHint()" [error]="errorOf(form.toDate)">
            <sr-date [formField]="form.toDate" [minDate]="model().fromDate ?? firstDay" [maxDate]="lastDay" [openAt]="model().fromDate ?? yearStart" />
          </sr-field>
        </div>
      </sr-dialog-body>
      <sr-dialog-footer>
        @if (canDelete) {
          <button srButton type="button" variant="danger" class="start" [loading]="deleting()" (click)="remove()" i18n="@@holidays.delete">
            امسح العطلة
          </button>
        }
        <button srButton type="button" (click)="ref.close()" i18n="@@confirm.cancel">رجوع</button>
        <button srButton type="submit" variant="primary" [loading]="form().submitting()" i18n="@@regions.save">احفظ</button>
      </sr-dialog-footer>
    </form>
  `,
  styles: `
    form {
      display: flex;
      flex-direction: column;
      min-block-size: 0;
    }
    .days {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 12px;
    }
    .start {
      margin-inline-end: auto;
    }
    @media (max-width: 520px) {
      .days {
        grid-template-columns: 1fr;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HolidayModal {
  private readonly service = inject(LeaveTypesService);
  private readonly confirm = inject(ConfirmService);
  private readonly language = inject(LanguageService);
  private readonly data = inject<HolidayModalData>(DIALOG_DATA);
  private readonly holiday = this.data.holiday;
  protected readonly ref = inject<DialogRef<HolidayModalResult>>(DialogRef);

  protected readonly heading = this.holiday ? $localize`:@@holidays.edit:تعديل العطلة` : $localize`:@@holidays.new:عطلة جديدة`;
  protected readonly canDelete = !!this.holiday && inject(AuthService).can(AdminPermissions.leaveTypesDelete);
  protected readonly firstDay = isoDay(LeaveLimits.minYear, 0, 1);
  protected readonly lastDay = isoDay(LeaveLimits.maxYear, 11, 31);
  /** A new holiday in another year than this one: the calendar opens on that year's January. */
  protected readonly yearStart = this.data.year === parseDay(today())!.getUTCFullYear() ? null : isoDay(this.data.year, 0, 1);
  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  protected readonly deleting = signal(false);

  protected readonly model = signal<HolidayForm>({
    nameAr: this.holiday?.nameAr ?? '',
    nameEn: this.holiday?.nameEn ?? '',
    fromDate: this.holiday?.fromDate ?? null,
    // A one-day holiday shows «لحد» empty, the way it was entered.
    toDate: this.holiday && this.holiday.toDate !== this.holiday.fromDate ? this.holiday.toDate : null,
  });
  protected readonly form = form(this.model, holidaySchema, { submission: { action: () => this.save() } });

  /** «يوم واحد» while «لحد» is empty, else how many days the run is. */
  protected readonly toHint = computed(() => {
    const { fromDate, toDate } = this.model();
    if (!fromDate || !toDate) {
      return $localize`:@@holidays.toHint:سيبها فاضية لو العطلة يوم واحد.`;
    }
    return toDate < fromDate ? '' : countDays(this.language.intlLocale(), daysBetween(fromDate, toDate));
  });

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const { fromDate, toDate } = this.model();
    const body = { ...toNames(this.model()), fromDate: fromDate!, toDate };
    try {
      await firstValueFrom(this.holiday ? this.service.updateHoliday(this.holiday.id, body) : this.service.addHoliday(body));
      this.ref.close({ saved: body.fromDate });
      return undefined;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      if (error.code === LeaveErrors.holidayDuplicate) {
        return { kind: 'server', message: error.message, fieldTree: this.form.nameAr };
      }
      const fieldErrors = serverErrors(this.form, error);
      if (fieldErrors.length === 0) {
        this.error.set(error);
      }
      return fieldErrors;
    }
  }

  protected async remove(): Promise<void> {
    const holiday = this.holiday!;
    const name = holiday.name;
    const sure = await this.confirm.ask({
      title: $localize`:@@holidays.deleteTitle:تمسح عطلة «${name}:name:»؟`,
      message: $localize`:@@holidays.deleteText:الأيام دي هتتحسب أيام شغل عادية في الحضور والمرتبات.`,
      confirmLabel: $localize`:@@regions.delete:امسح`,
      danger: true,
    });
    if (!sure) {
      return;
    }
    this.error.set(null);
    this.deleting.set(true);
    try {
      await firstValueFrom(this.service.removeHoliday(holiday.id));
      this.ref.close({ deleted: true });
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      this.error.set(error);
    } finally {
      this.deleting.set(false);
    }
  }
}
