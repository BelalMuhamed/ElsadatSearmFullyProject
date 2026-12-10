import { ChangeDetectionStrategy, Component, booleanAttribute, inject, input, output, signal } from '@angular/core';
import { FormField, FormRoot, TreeValidationResult, form, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { AuthService } from '../../core/auth/auth.service';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { Button } from '../../shared/ui/button/button';
import { Field } from '../../shared/ui/field/field';
import { Note } from '../../shared/ui/note/note';
import { Password } from '../../shared/ui/password/password';

/** The answer when the current password isn't right (contract M1 §3.1). */
export const wrongPasswordCode = 'Auth.WrongPassword';

const emptyForm = { currentPassword: '', newPassword: '', confirmPassword: '' };

/**
 * Change my password (M1-S5): the current one, the new one and the new one again. Used by the
 * profile screen's «كلمة المرور» tab and by the page a user with a temporary password lands on.
 * The password rules are the server's; its messages show under the new password.
 */
@Component({
  selector: 'sr-password-form',
  imports: [Button, Field, FormField, FormRoot, Note, Password],
  template: `
    <form [formRoot]="form">
      @if (error(); as failure) {
        <sr-note class="alert" tone="bad" role="alert">
          <span>{{ failure.message }}</span>
          @if (failure.traceId) {
            <bdi class="trace mono">{{ failure.traceId }}</bdi>
          }
        </sr-note>
      }

      <!-- For the browser's password manager: which account the new password belongs to. -->
      <input type="text" autocomplete="username" [value]="auth.user()?.userName ?? ''" hidden />

      <sr-field [label]="currentLabel()" required [error]="errorOf(form.currentPassword)">
        <sr-password class="current" [lg]="lg()" autocomplete="current-password" [formField]="form.currentPassword" />
      </sr-field>
      <sr-field i18n-label="@@password.new" label="كلمة المرور الجديدة" required i18n-hint="@@password.hint" hint="٦ حروف على الأقل، فيهم رقم وحرف إنجليزي صغير." [error]="errorOf(form.newPassword)">
        <sr-password class="new" [lg]="lg()" autocomplete="new-password" [formField]="form.newPassword" />
      </sr-field>
      <sr-field i18n-label="@@password.confirm" label="اكتب الجديدة تاني" required [error]="errorOf(form.confirmPassword)">
        <sr-password class="confirm" [lg]="lg()" autocomplete="new-password" [formField]="form.confirmPassword" />
      </sr-field>

      <button srButton type="submit" class="submit" variant="primary" size="lg" [block]="lg()" [loading]="form().submitting()" i18n="@@password.submit">غيّر كلمة المرور</button>
    </form>
  `,
  styles: `
    form {
      display: flex;
      flex-direction: column;
      gap: 18px;
    }
    .submit {
      align-self: flex-start;
    }
    .trace {
      display: block;
      font-size: 11px;
      color: var(--sr-text-muted);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasswordForm {
  protected readonly auth = inject(AuthService);

  /** What the current password is called here («كلمة المرور المؤقتة» on the first sign-in). */
  readonly currentLabel = input($localize`:@@password.current:كلمة المرور الحالية`);
  /** The taller boxes and full-width button of the sign-in screens. */
  readonly lg = input(false, { transform: booleanAttribute });
  /** The password was changed. */
  readonly changed = output<void>();

  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);

  private readonly model = signal(emptyForm);
  protected readonly form = form(
    this.model,
    (path) => {
      required(path.currentPassword, { message: $localize`:@@password.currentRequired:اكتب كلمة المرور الحالية.` });
      required(path.newPassword, { message: $localize`:@@password.newRequired:اكتب كلمة المرور الجديدة.` });
      const mismatch = $localize`:@@password.mismatch:مش زي كلمة المرور الجديدة.`;
      validate(path.confirmPassword, ({ value, valueOf }) =>
        value() === valueOf(path.newPassword) ? null : { kind: 'mismatch', message: mismatch },
      );
    },
    { submission: { action: () => this.save() } },
  );

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const { currentPassword, newPassword } = this.model();
    try {
      await firstValueFrom(this.auth.changePassword(currentPassword, newPassword), { defaultValue: undefined });
      this.form().reset(emptyForm);
      this.changed.emit();
      return undefined;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      if (error.code === wrongPasswordCode) {
        return { kind: 'server', message: error.message, fieldTree: this.form.currentPassword };
      }
      const fieldErrors = serverErrors(this.form, error);
      if (fieldErrors.length === 0) {
        this.error.set(error);
      }
      return fieldErrors;
    }
  }
}
