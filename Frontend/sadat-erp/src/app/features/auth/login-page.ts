import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiError } from '../../core/api/api.models';
import { AuthService, authPaths, safeReturnUrl } from '../../core/auth/auth.service';
import { Language, LanguageService } from '../../core/i18n/language.service';
import { Theme, ThemeService } from '../../core/theme/theme.service';
import { Button } from '../../shared/ui/button/button';
import { Field, InputControl } from '../../shared/ui/field/field';
import { Note } from '../../shared/ui/note/note';

/**
 * Screen 1 — sign-in (FE-S2, D52). Username, email or phone + password on today's
 * `POST /api/auth/login`; «افتكرني» picks where the session is kept (D50 a). After sign-in the
 * user returns to the page they asked for, or must first change the initial password (D17).
 */
@Component({
  selector: 'sr-login-page',
  imports: [Button, Field, InputControl, Note],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly language = inject(LanguageService);
  protected readonly theme = inject(ThemeService);

  protected readonly identifier = signal('');
  protected readonly password = signal('');
  protected readonly remember = signal(true);
  protected readonly showPassword = signal(false);
  protected readonly capsLock = signal(false);
  protected readonly sending = signal(false);
  /** Set after the first submit, so empty fields are flagged only once the user tried. */
  protected readonly submitted = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly forgotHint = signal(false);

  protected readonly identifierMissing = computed(() => this.submitted() && !this.identifier().trim());
  protected readonly passwordMissing = computed(() => this.submitted() && !this.password());

  protected readonly languages: readonly { readonly id: Language; readonly label: string }[] = [
    { id: 'ar', label: 'العربية' },
    { id: 'en', label: 'English' },
  ];
  protected readonly themes: readonly { readonly id: Theme; readonly label: string }[] = [
    { id: 'dark', label: $localize`:@@login.themeDark:داكن` },
    { id: 'light', label: $localize`:@@login.themeLight:فاتح` },
  ];

  protected readonly showLabel = $localize`:@@login.showPassword:إظهار كلمة المرور`;
  protected readonly hideLabel = $localize`:@@login.hidePassword:إخفاء كلمة المرور`;
  protected readonly identifierRequired = $localize`:@@login.identifierRequired:اكتب اسم المستخدم أو الموبايل.`;
  protected readonly passwordRequired = $localize`:@@login.passwordRequired:اكتب كلمة المرور.`;
  protected readonly forgotText = $localize`:@@login.forgotHint:كلّم مسؤول النظام في شركتك، وهو هيعملك كلمة مرور مؤقتة تغيّرها أول ما تدخل.`;

  /** The current year in the chosen digits, without grouping (٢٠٢٦, not ٢٬٠٢٦). */
  protected readonly year = computed(() =>
    new Intl.NumberFormat(this.language.intlLocale(), { useGrouping: false }).format(new Date().getFullYear()),
  );

  protected submit(event: Event): void {
    event.preventDefault();
    this.submitted.set(true);
    this.error.set(null);
    if (this.sending() || !this.identifier().trim() || !this.password()) {
      return;
    }
    this.sending.set(true);
    this.auth.login(this.identifier(), this.password(), this.remember()).subscribe({
      next: (user) => {
        const target = user.mustChangePassword
          ? authPaths.changePassword
          : safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
        void this.router.navigateByUrl(target);
      },
      error: (error: unknown) => {
        this.sending.set(false);
        // Clear the password for the next try, without flagging it as missing under the server's message.
        this.password.set('');
        this.submitted.set(false);
        this.error.set(error instanceof ApiError ? error : null);
      },
    });
  }

  /** Shows the Caps Lock warning while it is on (keyboard events only report it). */
  protected checkCapsLock(event: KeyboardEvent): void {
    this.capsLock.set(event.getModifierState?.('CapsLock') ?? false);
  }

  protected read(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }

  protected checked(event: Event): boolean {
    return (event.target as HTMLInputElement).checked;
  }
}
