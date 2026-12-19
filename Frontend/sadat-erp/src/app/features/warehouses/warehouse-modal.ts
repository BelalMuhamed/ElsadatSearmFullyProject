import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, Injector, afterNextRender, inject, signal, viewChild } from '@angular/core';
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

interface Keeper {
  readonly id: string;
  readonly name: string;
}

const warehouseSchema = schema<NamesForm>((path) => nameRules(path.nameAr, path.nameEn));

/** «+ مخزن جديد» and «تعديل»: the names, the keepers (D150) and the default. Closes with true once saved. */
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
          i18n-label="@@warehouses.keepers"
          label="أمناء المخزن"
          i18n-hint="@@warehouses.keepersHint"
          hint="كلهم بنفس الحقوق: بيحوّلوا من المخزن، وبيردّوا على الطلبات منه، وبيوصلهم تنبيهاته."
          [error]="keepersError()"
        >
          <sr-combobox required i18n-placeholder="@@warehouses.addKeeper" placeholder="ضيف أمين" [search]="searchKeepers" (valueChange)="add($event)" />
        </sr-field>
        @if (keepers().length) {
          <ul class="keepers" i18n-aria-label="@@warehouses.keepers" aria-label="أمناء المخزن">
            @for (keeper of keepers(); track keeper.id) {
              <li>
                {{ keeper.name }}
                <button type="button" (click)="remove(keeper)" i18n-aria-label="@@warehouses.removeKeeper" aria-label="شيل {{ keeper.name }}">✕</button>
              </li>
            }
          </ul>
        }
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
    .keepers {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .keepers li {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding-inline-start: 12px;
      border: 1px solid var(--sr-control-border);
      border-radius: var(--sr-radius-control);
      background: var(--sr-control-bg);
      font-size: 13px;
      overflow-wrap: anywhere;
    }
    .keepers button {
      flex: none;
      inline-size: 32px;
      block-size: 32px;
      padding: 0;
      border: 0;
      background: transparent;
      color: var(--sr-text-muted);
      cursor: pointer;
    }
    .keepers button:hover {
      color: var(--sr-bad);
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

  private readonly model = signal(toNamesForm(this.warehouse));
  protected readonly form = form(this.model, warehouseSchema, { submission: { action: () => this.save() } });

  // ---- Keepers -----------------------------------------------------------------------------------

  private readonly injector = inject(Injector);
  private readonly adder = viewChild.required(Combobox);
  protected readonly keepers = signal<readonly Keeper[]>(this.warehouse?.keepers ?? []);
  protected readonly keepersError = signal('');
  /** The names the searches answered, by id: a choice also shows the category. */
  private readonly found = new Map<string, string>();

  protected add(option: ComboboxOption | null): void {
    if (!option) {
      return;
    }
    const id = String(option.id);
    this.keepersError.set('');
    if (!this.keepers().some((keeper) => keeper.id === id)) {
      this.keepers.update((keepers) => [...keepers, { id, name: this.found.get(id) ?? option.label }]);
    }
    // Ready for the next one.
    afterNextRender({ write: () => this.adder().value.set(null) }, { injector: this.injector });
  }

  protected remove(keeper: Keeper): void {
    this.keepersError.set('');
    this.keepers.update((keepers) => keepers.filter(({ id }) => id !== keeper.id));
  }

  protected readonly searchKeepers: ComboboxSearch = (term) =>
    this.service
      .keepers(term)
      .pipe(
        map((users) =>
          users.map((user) => {
            this.found.set(user.id, user.name);
            return { id: user.id, label: user.categoryName ? `${user.name} · ${user.categoryName}` : user.name };
          }),
        ),
      );

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    this.keepersError.set('');
    const body = {
      ...toNames(this.model()),
      keeperUserIds: this.keepers().map(({ id }) => id),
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
        this.keepersError.set(error.message);
        return undefined;
      }
      const fieldErrors = serverErrors(this.form, error);
      if (fieldErrors.length === 0) {
        this.error.set(error);
      }
      return fieldErrors;
    }
  }
}
