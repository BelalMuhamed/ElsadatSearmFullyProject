import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, TreeValidationResult, form } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { namesSchema, toNames, toNamesForm } from '../../shared/forms/names';
import { Button, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note } from '../../shared/ui';
import { Governorate, RegionErrors } from './regions.models';
import { RegionsService } from './regions.service';

/** What the regions page passes: the governorate to rename, or nothing for a new one. */
export interface GovernorateModalData {
  readonly governorate?: Governorate;
}

/** «+ محافظة» and «تعديل المحافظة»: the two names. Closes with the governorate's id once saved. */
@Component({
  selector: 'sr-governorate-modal',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Field, FormField, FormRoot, InputControl, Note],
  template: `
    <form [formRoot]="form">
      <sr-dialog-header [heading]="heading" />
      <sr-dialog-body>
        @if (error(); as failure) {
          <sr-note tone="bad" role="alert">{{ failure.message }}</sr-note>
        }
        <sr-field i18n-label="@@regions.nameAr" label="الاسم بالعربي" required [error]="errorOf(form.nameAr)">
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
      </sr-dialog-body>
      <sr-dialog-footer>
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
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class GovernorateModal {
  private readonly regions = inject(RegionsService);
  private readonly governorate = inject<GovernorateModalData>(DIALOG_DATA).governorate;
  protected readonly ref = inject<DialogRef<number>>(DialogRef);

  protected readonly heading = this.governorate
    ? $localize`:@@regions.editGovernorate:تعديل المحافظة`
    : $localize`:@@regions.newGovernorate:محافظة جديدة`;
  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  private readonly model = signal(toNamesForm(this.governorate));
  protected readonly form = form(this.model, namesSchema, { submission: { action: () => this.save() } });

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const names = toNames(this.model());
    try {
      const id = this.governorate
        ? (await firstValueFrom(this.regions.updateGovernorate(this.governorate.id, names)), this.governorate.id)
        : await firstValueFrom(this.regions.addGovernorate(names));
      this.ref.close(id);
      return undefined;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      if (error.code === RegionErrors.governorateNameTaken) {
        return { kind: 'server', message: error.message, fieldTree: this.form.nameAr };
      }
      const fieldErrors = serverErrors(this.form, error);
      if (fieldErrors.length === 0) {
        this.error.set(error);
      }
      return fieldErrors;
    }
  }
}
