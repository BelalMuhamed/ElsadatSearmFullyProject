import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, TreeValidationResult, form, schema } from '@angular/forms/signals';
import { firstValueFrom, map } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { NamesForm, nameRules, toNames, toNamesForm } from '../../shared/forms/names';
import { Button, DialogBody, DialogFooter, DialogHeader, Field, InputControl, Note, Switch } from '../../shared/ui';
import { Combobox, ComboboxOption, ComboboxSearch } from '../../shared/ui/combobox/combobox';
import { Warehouse, WarehouseErrors } from './warehouses.models';
import { WarehousesService } from './warehouses.service';

/** What the warehouses page passes: the warehouse to edit, or nothing for a new one. */
export interface WarehouseModalData {
  readonly warehouse?: Warehouse;
}

interface WarehouseForm extends NamesForm {
  /** Named as the server names it, so its field errors land here. */
  keeperUserId: ComboboxOption | null;
}

const warehouseSchema = schema<WarehouseForm>((path) => nameRules(path.nameAr, path.nameEn));

/** «+ مخزن جديد» and «تعديل»: the names, the keeper and the default. Closes with true once saved. */
@Component({
  selector: 'sr-warehouse-modal',
  imports: [Button, Combobox, DialogBody, DialogFooter, DialogHeader, Field, FormField, FormRoot, InputControl, Note, Switch],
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
        <sr-field
          i18n-label="@@warehouses.keeper"
          label="أمين المخزن"
          i18n-hint="@@warehouses.keeperHint"
          hint="بيوصله تنبيه لما صنف ينزل تحت الحد الأدنى، أو لما ييجي له تحويل."
          [error]="errorOf(form.keeperUserId)"
        >
          <sr-combobox [formField]="form.keeperUserId" [search]="searchKeepers" />
        </sr-field>
        <div class="default">
          <sr-switch [(checked)]="isDefault" [locked]="!!defaultLock"><ng-container i18n="@@warehouses.makeDefault">المخزن الافتراضي</ng-container></sr-switch>
          <span class="hint">{{ defaultLock || defaultHint }}</span>
        </div>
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
    .default {
      display: flex;
      flex-direction: column;
      gap: 6px;
    }
    .hint {
      color: var(--sr-text-muted);
      font-size: 12px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WarehouseModal {
  private readonly service = inject(WarehousesService);
  private readonly warehouse = inject<WarehouseModalData>(DIALOG_DATA).warehouse;
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);

  protected readonly heading = this.warehouse ? $localize`:@@warehouses.edit:تعديل المخزن` : $localize`:@@warehouses.newTitle:مخزن جديد`;
  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  protected readonly isDefault = signal(this.warehouse?.isDefault ?? false);
  protected readonly defaultHint = $localize`:@@warehouses.defaultHint:لو فعّلته، هيتشال من المخزن الافتراضي الحالي.`;
  /** Why the default can't change here (the server refuses the same); '' = it can. */
  protected readonly defaultLock = this.warehouse?.isDefault
    ? $localize`:@@warehouses.defaultLocked:عشان تغيّره، خلّي مخزن تاني افتراضي.`
    : this.warehouse?.status === 'Inactive'
      ? $localize`:@@warehouses.defaultInactive:المخزن موقوف. شغّله الأول.`
      : '';

  private readonly model = signal<WarehouseForm>({
    ...toNamesForm(this.warehouse),
    keeperUserId: this.warehouse?.keeper ? { id: this.warehouse.keeper.id, label: this.warehouse.keeper.name } : null,
  });
  protected readonly form = form(this.model, warehouseSchema, { submission: { action: () => this.save() } });

  protected readonly searchKeepers: ComboboxSearch = (term) =>
    this.service
      .keepers(term)
      .pipe(map((users) => users.map((user) => ({ id: user.id, label: user.categoryName ? `${user.name} · ${user.categoryName}` : user.name }))));

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const model = this.model();
    const body = {
      ...toNames(model),
      keeperUserId: model.keeperUserId ? String(model.keeperUserId.id) : null,
      isDefault: this.isDefault(),
    };
    try {
      await firstValueFrom(this.warehouse ? this.service.update(this.warehouse.id, body) : this.service.add(body));
      this.ref.close(true);
      return undefined;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      if (error.code === WarehouseErrors.nameTaken) {
        return { kind: 'server', message: error.message, fieldTree: this.form.nameAr };
      }
      if (error.code === WarehouseErrors.invalidKeeper) {
        return { kind: 'server', message: error.message, fieldTree: this.form.keeperUserId };
      }
      const fieldErrors = serverErrors(this.form, error);
      if (fieldErrors.length === 0) {
        this.error.set(error);
      }
      return fieldErrors;
    }
  }
}
