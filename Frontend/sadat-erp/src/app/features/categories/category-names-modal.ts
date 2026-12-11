import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, TreeValidationResult, form } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { Button, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note } from '../../shared/ui';
import { CategoryDetails, nameTakenCode } from './categories.models';
import { CategoriesService } from './categories.service';
import { categorySchema, toForm, toNames } from './category-form';

/** «عدّل الاسم والوصف» (D92): renames a category, its permissions as they were saved. Closes with true once saved. */
@Component({
  selector: 'sr-category-names-modal',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, Field, FormField, FormRoot, InputControl, Note],
  template: `
    <form [formRoot]="form">
      <sr-dialog-header i18n-heading="@@categories.rename" heading="عدّل الاسم والوصف" />
      <sr-dialog-body>
        @if (error(); as failure) {
          <sr-note tone="bad" role="alert">{{ failure.message }}</sr-note>
        }
        <sr-field i18n-label="@@categories.name" label="اسم الفئة" required [error]="errorOf(form.nameAr)">
          <input class="name" srInput type="text" cdkFocusInitial autocomplete="off" [formField]="form.nameAr" />
        </sr-field>
        <sr-field i18n-label="@@categories.nameEn" label="الاسم بالإنجليزي" i18n-hint="@@categories.nameEnHint" hint="بيظهر في النسخة الإنجليزي. لو سبته فاضي هيظهر العربي." [error]="errorOf(form.nameEn)">
          <input srInput type="text" dir="ltr" autocomplete="off" [formField]="form.nameEn" />
        </sr-field>
        <sr-field i18n-label="@@categories.description" label="وصف قصير" [error]="errorOf(form.description)">
          <input srInput type="text" autocomplete="off" [formField]="form.description" />
        </sr-field>
      </sr-dialog-body>
      <sr-dialog-footer>
        <button srButton type="button" (click)="ref.close()" i18n="@@confirm.cancel">رجوع</button>
        <button srButton type="submit" variant="primary" [loading]="form().submitting()" i18n="@@categories.saveNames">احفظ</button>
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
export class CategoryNamesModal {
  private readonly categories = inject(CategoriesService);
  private readonly category = inject<CategoryDetails>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);

  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  private readonly model = signal(toForm(this.category));
  protected readonly form = form(this.model, categorySchema, { submission: { action: () => this.save() } });

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const { id, permissionIds, rowVersion } = this.category;
    try {
      await firstValueFrom(this.categories.update(id, { ...toNames(this.model()), permissionIds }, rowVersion));
      this.ref.close(true);
      return undefined;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      if (error.code === nameTakenCode) {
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
