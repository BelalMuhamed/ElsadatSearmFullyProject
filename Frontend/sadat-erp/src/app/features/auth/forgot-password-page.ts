import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { AuthService } from '../../core/auth/auth.service';
import { errorOf } from '../../shared/forms/forms';
import { Button } from '../../shared/ui/button/button';
import { Field, InputControl } from '../../shared/ui/field/field';
import { Note } from '../../shared/ui/note/note';
import { AuthLayout } from './auth-layout';

/**
 * Screen 2 — forgot password (M1-S5): asks the administrator for a temporary password. The answer is
 * the same whether the account exists or not, so nobody can use it to find out who has an account.
 */
@Component({
  selector: 'sr-forgot-password-page',
  imports: [AuthLayout, Button, Field, FormField, FormRoot, InputControl, Note, RouterLink],
  templateUrl: './forgot-password-page.html',
  styleUrl: './auth-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForgotPasswordPage {
  private readonly auth = inject(AuthService);

  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);
  protected readonly sent = signal(false);

  private readonly model = signal({ identifier: '' });
  protected readonly form = form(
    this.model,
    (path) => {
      const missing = $localize`:@@login.identifierRequired:اكتب اسم المستخدم أو الموبايل.`;
      validate(path.identifier, ({ value }) => (value().trim() ? null : { kind: 'required', message: missing }));
    },
    { submission: { action: () => this.request() } },
  );

  private async request(): Promise<void> {
    this.error.set(null);
    this.sent.set(false);
    try {
      await firstValueFrom(this.auth.forgotPassword(this.model().identifier));
      this.sent.set(true);
    } catch (error: unknown) {
      this.error.set(error instanceof ApiError ? error : null);
    }
  }
}
