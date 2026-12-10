import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import { FormField, FormRoot, TreeValidationResult, email, form, pattern, required } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { AuthService } from '../../core/auth/auth.service';
import { errorOf, serverErrors } from '../../shared/forms/forms';
import { Button } from '../../shared/ui/button/button';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { Field, InputControl } from '../../shared/ui/field/field';
import { Note } from '../../shared/ui/note/note';
import { Password } from '../../shared/ui/password/password';
import { ToastService } from '../../shared/ui/toast/toast';
import { MyProfile } from './me.models';
import { MeService } from './me.service';
import { wrongPasswordCode } from './password-form';

/** The server's refusals that belong under one field (contract M1 §3.1). */
const fieldOfCode: Readonly<Record<string, 'userName' | 'phoneNumber' | 'email' | 'currentPassword'>> = {
  'User.UserNameTaken': 'userName',
  'User.PhoneTaken': 'phoneNumber',
  'User.EmailTaken': 'email',
  [wrongPasswordCode]: 'currentPassword',
};

/** The same rules as the server's `UpdateMyProfileRequest`. */
const userNamePattern = /^[a-zA-Z0-9\-._@+]+$/;
const phonePattern = /^\+?[0-9]{8,15}$/;

/**
 * The profile screen's «البيانات» tab (screen 7): what I sign in with. Changing the username or the
 * phone asks for the current password (D85), warns, and signs out of every device.
 */
@Component({
  selector: 'sr-profile-details',
  imports: [Button, Field, FormField, FormRoot, InputControl, Note, Password],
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

      <div class="grid">
        <sr-field i18n-label="@@profile.fullName" label="الاسم">
          <input srInput type="text" readonly dir="auto" [value]="profile().fullName" />
        </sr-field>
        <sr-field i18n-label="@@profile.userName" label="اسم المستخدم" required [error]="errorOf(form.userName)">
          <input class="user-name" srInput ltr type="text" autocomplete="username" autocapitalize="off" spellcheck="false" [formField]="form.userName" />
        </sr-field>
        <sr-field i18n-label="@@profile.phone" label="الموبايل" required [error]="errorOf(form.phoneNumber)">
          <input class="phone" srInput ltr type="tel" autocomplete="tel" [formField]="form.phoneNumber" />
        </sr-field>
        <sr-field i18n-label="@@profile.email" label="الإيميل" required [error]="errorOf(form.email)">
          <input class="email" srInput ltr type="email" autocomplete="email" [formField]="form.email" />
        </sr-field>
      </div>

      @if (loginChanged()) {
        <sr-note class="sign-out" tone="warn" i18n="@@profile.loginChanged">إنت بتغيّر اللي بتدخل بيه. بعد الحفظ هتطلع من كل الأجهزة وتدخل تاني بالجديد.</sr-note>
        <div class="grid">
          <sr-field i18n-label="@@password.current" label="كلمة المرور الحالية" required i18n-hint="@@profile.passwordHint" hint="علشان نتأكد إن إنت اللي بتغيّر." [error]="errorOf(form.currentPassword)">
            <sr-password autocomplete="current-password" [formField]="form.currentPassword" />
          </sr-field>
        </div>
      }

      <button srButton type="submit" class="submit" variant="primary" size="lg" [loading]="form().submitting()" i18n="@@profile.save">احفظ البيانات</button>
    </form>
  `,
  styles: `
    form {
      display: flex;
      flex-direction: column;
      gap: 18px;
    }
    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(min(320px, 100%), 1fr));
      gap: 16px;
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
export class ProfileDetails {
  private readonly me = inject(MeService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly toast = inject(ToastService);

  readonly profile = input.required<MyProfile>();
  /** The new data is saved (and the session goes on). */
  readonly saved = output<MyProfile>();

  protected readonly errorOf = errorOf;
  protected readonly error = signal<ApiError | null>(null);

  private readonly model = linkedSignal(() => {
    const { userName, phoneNumber, email: address } = this.profile();
    return { userName: userName ?? '', phoneNumber: phoneNumber ?? '', email: address ?? '', currentPassword: '' };
  });

  /** The username (not only its letters' case) or the phone differs from the saved one. */
  protected readonly loginChanged = computed(() => {
    const { userName, phoneNumber } = this.model();
    const saved = this.profile();
    return userName.toLowerCase() !== (saved.userName ?? '').toLowerCase() || phoneNumber !== (saved.phoneNumber ?? '');
  });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.userName, { message: $localize`:@@profile.userNameRequired:اكتب اسم المستخدم.` });
      pattern(path.userName, userNamePattern, {
        message: $localize`:@@profile.userNameInvalid:حروف إنجليزي وأرقام و . _ - بس، من غير مسافات.`,
      });
      required(path.phoneNumber, { message: $localize`:@@profile.phoneRequired:اكتب رقم الموبايل.` });
      pattern(path.phoneNumber, phonePattern, { message: $localize`:@@profile.phoneInvalid:رقم الموبايل مش مظبوط.` });
      required(path.email, { message: $localize`:@@profile.emailRequired:اكتب الإيميل.` });
      email(path.email, { message: $localize`:@@profile.emailInvalid:الإيميل مش مظبوط.` });
      required(path.currentPassword, {
        message: $localize`:@@password.currentRequired:اكتب كلمة المرور الحالية.`,
        when: () => this.loginChanged(),
      });
    },
    { submission: { action: () => this.save() } },
  );

  private async save(): Promise<TreeValidationResult> {
    this.error.set(null);
    const { currentPassword, ...values } = this.model();
    const loginChanged = this.loginChanged();
    if (loginChanged && !(await this.confirmSignOut())) {
      return undefined;
    }
    try {
      const { signedOut } = await firstValueFrom(this.me.update(loginChanged ? { ...values, currentPassword } : values));
      if (signedOut) {
        this.auth.sessionExpired();
        return undefined;
      }
      this.toast.success($localize`:@@profile.saved:بياناتك اتحفظت.`);
      this.saved.emit({ ...this.profile(), ...values });
      return undefined;
    } catch (error: unknown) {
      if (!(error instanceof ApiError)) {
        throw error;
      }
      const field = fieldOfCode[error.code];
      if (field) {
        return { kind: 'server', message: error.message, fieldTree: this.form[field] };
      }
      const fieldErrors = serverErrors(this.form, error);
      if (fieldErrors.length === 0) {
        this.error.set(error);
      }
      return fieldErrors;
    }
  }

  private confirmSignOut(): Promise<boolean> {
    return this.confirm.ask({
      title: $localize`:@@profile.confirmTitle:تغيّر بيانات الدخول؟`,
      message: $localize`:@@profile.confirmText:هتطلع من كل الأجهزة، حتى ده، وتدخل تاني بالبيانات الجديدة.`,
      confirmLabel: $localize`:@@profile.confirmAction:غيّر واخرج`,
    });
  }
}
