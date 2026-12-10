import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormField, FormRoot, form, required, validate } from '@angular/forms/signals';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { AuthService, authPaths, safeReturnUrl } from '../../core/auth/auth.service';
import { Language, LanguageService } from '../../core/i18n/language.service';
import { Theme, ThemeService } from '../../core/theme/theme.service';
import { errorOf } from '../../shared/forms/forms';
import { Button } from '../../shared/ui/button/button';
import { Field, InputControl } from '../../shared/ui/field/field';
import { Note } from '../../shared/ui/note/note';
import { Password } from '../../shared/ui/password/password';
import { AuthLayout } from './auth-layout';

/**
 * Screen 1 — sign-in (FE-S2, M1-S5). Username, email or phone + password on `POST /api/auth/login`;
 * «افتكرني» picks how long the session lasts (D50). After sign-in the user returns to the page they
 * asked for, or must first change the initial password (D17).
 */
@Component({
  selector: 'sr-login-page',
  imports: [AuthLayout, Button, Field, FormField, FormRoot, InputControl, Note, Password, RouterLink],
  templateUrl: './login-page.html',
  styleUrl: './auth-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly language = inject(LanguageService);
  protected readonly theme = inject(ThemeService);

  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);

  private readonly model = signal({ identifier: '', password: '', remember: true });
  protected readonly form = form(
    this.model,
    (path) => {
      const identifierRequired = $localize`:@@login.identifierRequired:اكتب اسم المستخدم أو الموبايل.`;
      validate(path.identifier, ({ value }) => (value().trim() ? null : { kind: 'required', message: identifierRequired }));
      required(path.password, { message: $localize`:@@login.passwordRequired:اكتب كلمة المرور.` });
    },
    { submission: { action: () => this.signIn() } },
  );

  protected readonly languages: readonly { readonly id: Language; readonly label: string }[] = [
    { id: 'ar', label: 'العربية' },
    { id: 'en', label: 'English' },
  ];
  protected readonly themes: readonly { readonly id: Theme; readonly label: string }[] = [
    { id: 'dark', label: $localize`:@@login.themeDark:داكن` },
    { id: 'light', label: $localize`:@@login.themeLight:فاتح` },
  ];

  private async signIn(): Promise<void> {
    this.error.set(null);
    const { identifier, password, remember } = this.model();
    try {
      const user = await firstValueFrom(this.auth.login(identifier, password, remember));
      const target = user.mustChangePassword
        ? authPaths.changePassword
        : safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
      await this.router.navigateByUrl(target);
    } catch (error: unknown) {
      // Clear the password for the next try, without flagging it as missing under the server's message.
      this.form().reset({ identifier, password: '', remember });
      this.error.set(error instanceof ApiError ? error : null);
    }
  }
}
