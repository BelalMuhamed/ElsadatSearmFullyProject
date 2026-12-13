import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, WritableSignal, inject, signal } from '@angular/core';
import { FieldTree, FormField, FormRoot, TreeValidationResult, form } from '@angular/forms/signals';
import { Observable, firstValueFrom, map } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { Names, NamesForm, namesSchema, toNames, toNamesForm } from '../../shared/forms/names';
import {
  Button,
  DialogBody,
  DialogFooter,
  DialogHeader,
  Field,
  InputControl,
  Note,
  Seg,
  SegOption,
} from '../../shared/ui';
import { AccountDetail, AccountErrors, AccountKind, CreatedAccount } from './accounts.models';
import { AccountsService } from './accounts.service';

/** What both modals get: the account to rename, or the parent to add under. */
export interface AccountModalData {
  readonly account: AccountDetail;
}

const modalStyles = `
  form {
    display: flex;
    flex-direction: column;
    min-block-size: 0;
  }
  .under {
    margin: 0;
    color: var(--sr-text-muted);
    font-size: 13px;
  }
  .under b {
    color: var(--sr-text);
  }
  .kind {
    display: flex;
    flex-direction: column;
    gap: 8px;
  }
  .label {
    color: var(--sr-text-soft);
    font-size: 12.5px;
    font-weight: 600;
  }
`;

/**
 * Sends the typed names with `call` and closes the modal with its answer. A name taken under the
 * same parent shows under the Arabic name; another field error under its field; the rest on top.
 */
async function sendNames<T>(
  target: FieldTree<NamesForm>,
  names: NamesForm,
  call: (names: Names) => Observable<T>,
  ref: DialogRef<T>,
  error: WritableSignal<ApiError | null>,
): Promise<TreeValidationResult> {
  error.set(null);
  try {
    ref.close(await firstValueFrom(call(toNames(names))));
    return undefined;
  } catch (failure: unknown) {
    if (!(failure instanceof ApiError)) {
      throw failure;
    }
    if (failure.code === AccountErrors.nameTaken) {
      return { kind: 'server', message: failure.message, fieldTree: target.nameAr };
    }
    const fieldErrors = serverErrors(target, failure);
    if (fieldErrors.length === 0) {
      error.set(failure);
    }
    return fieldErrors;
  }
}

/** «تعديل الاسم»: the two names only; the code, parent and kind never change. Closes with true once saved. */
@Component({
  selector: 'sr-account-names-modal',
  imports: [
    Button,
    DialogBody,
    DialogFooter,
    DialogHeader,
    Field,
    FormField,
    FormRoot,
    InputControl,
    Note,
  ],
  template: `
    <form [formRoot]="form">
      <sr-dialog-header i18n-heading="@@accounts.renameTitle" heading="تعديل اسم الحساب" />
      <sr-dialog-body>
        <p class="under">
          <bdi>{{ account.code }}</bdi> · <b>{{ account.name }}</b>
        </p>
        @if (error(); as failure) {
          <sr-note tone="bad" role="alert">{{ failure.message }}</sr-note>
        }
        <sr-field i18n-label="@@accounts.nameAr" label="الاسم بالعربي" required [error]="errorOf(form.nameAr)">
          <input srInput type="text" cdkFocusInitial autocomplete="off" [formField]="form.nameAr" />
        </sr-field>
        <sr-field
          i18n-label="@@accounts.nameEn"
          label="الاسم بالإنجليزي"
          i18n-hint="@@accounts.nameEnHint"
          hint="بيظهر في النسخة الإنجليزي. لو سبته فاضي هيظهر العربي."
          [error]="errorOf(form.nameEn)"
        >
          <input srInput type="text" dir="ltr" autocomplete="off" [formField]="form.nameEn" />
        </sr-field>
      </sr-dialog-body>
      <sr-dialog-footer>
        <button srButton type="button" (click)="ref.close()" i18n="@@confirm.cancel">رجوع</button>
        <button
          srButton
          type="submit"
          variant="primary"
          [loading]="form().submitting()"
          i18n="@@accounts.save"
        >
          احفظ
        </button>
      </sr-dialog-footer>
    </form>
  `,
  styles: modalStyles,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountNamesModal {
  private readonly accounts = inject(AccountsService);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
  protected readonly account = inject<AccountModalData>(DIALOG_DATA).account;
  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  private readonly model = signal(toNamesForm(this.account));
  protected readonly form = form(this.model, namesSchema, { submission: { action: () => this.save() } });

  private save(): Promise<TreeValidationResult> {
    const rename = (names: Names) => this.accounts.rename(this.account.id, names).pipe(map(() => true));
    return sendNames(this.form, this.model(), rename, this.ref, this.error);
  }
}

/**
 * «+ حساب فرعي» under the chosen account (D117): the two names, and «عادي / خزنة / بنك» only inside
 * «النقدية والبنوك» (D116). The code comes from the server. Closes with the new account.
 */
@Component({
  selector: 'sr-new-account-modal',
  imports: [
    Button,
    DialogBody,
    DialogFooter,
    DialogHeader,
    Field,
    FormField,
    FormRoot,
    InputControl,
    Note,
    Seg,
  ],
  template: `
    <form [formRoot]="form">
      <sr-dialog-header i18n-heading="@@accounts.newTitle" heading="حساب فرعي جديد" />
      <sr-dialog-body>
        <p class="under">
          <span i18n="@@accounts.under">تحت:</span>&nbsp;<bdi>{{ account.code }}</bdi> ·
          <b>{{ account.name }}</b>
        </p>
        @if (error(); as failure) {
          <sr-note tone="bad" role="alert">{{ failure.message }}</sr-note>
        }
        <sr-field i18n-label="@@accounts.nameAr" label="الاسم بالعربي" required [error]="errorOf(form.nameAr)">
          <input srInput type="text" cdkFocusInitial autocomplete="off" [formField]="form.nameAr" />
        </sr-field>
        <sr-field
          i18n-label="@@accounts.nameEn"
          label="الاسم بالإنجليزي"
          i18n-hint="@@accounts.nameEnHint"
          hint="بيظهر في النسخة الإنجليزي. لو سبته فاضي هيظهر العربي."
          [error]="errorOf(form.nameEn)"
        >
          <input srInput type="text" dir="ltr" autocomplete="off" [formField]="form.nameEn" />
        </sr-field>
        @if (account.allowsCashOrBank) {
          <div class="kind">
            <span class="label" aria-hidden="true" i18n="@@accounts.kind">نوع الحساب</span>
            <sr-seg
              i18n-ariaLabel="@@accounts.kind"
              ariaLabel="نوع الحساب"
              [options]="kinds"
              [(value)]="kind"
            />
          </div>
        }
        <p class="under" i18n="@@accounts.codeHint">الكود بيتعمل لوحده بعد آخر حساب تحت الأب.</p>
      </sr-dialog-body>
      <sr-dialog-footer>
        <button srButton type="button" (click)="ref.close()" i18n="@@confirm.cancel">رجوع</button>
        <button
          srButton
          type="submit"
          variant="primary"
          [loading]="form().submitting()"
          i18n="@@accounts.add"
        >
          ضيف الحساب
        </button>
      </sr-dialog-footer>
    </form>
  `,
  styles: modalStyles,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NewAccountModal {
  private readonly accounts = inject(AccountsService);
  protected readonly ref = inject<DialogRef<CreatedAccount>>(DialogRef);
  protected readonly account = inject<AccountModalData>(DIALOG_DATA).account;
  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  private readonly model = signal(toNamesForm());
  protected readonly kind = signal<AccountKind | null>('Normal');
  protected readonly kinds: readonly SegOption<AccountKind>[] = [
    { value: 'Normal', label: $localize`:@@accounts.kind.normal:عادي` },
    { value: 'Cash', label: $localize`:@@accounts.kind.cash:خزنة` },
    { value: 'Bank', label: $localize`:@@accounts.kind.bank:بنك` },
  ];
  protected readonly form = form(this.model, namesSchema, { submission: { action: () => this.save() } });

  private save(): Promise<TreeValidationResult> {
    const add = (names: Names) => this.accounts.add({ ...names, parentId: this.account.id, ...this.chosenKind() });
    return sendNames(this.form, this.model(), add, this.ref, this.error);
  }

  /** A treasury or a bank only where it is allowed (D116); a normal account sends no kind. */
  private chosenKind(): { kind?: AccountKind } {
    const kind = this.kind();
    return this.account.allowsCashOrBank && kind && kind !== 'Normal' ? { kind } : {};
  }
}
