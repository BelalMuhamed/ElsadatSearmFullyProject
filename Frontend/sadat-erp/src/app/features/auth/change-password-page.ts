import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { Button } from '../../shared/ui/button/button';
import { ToastService } from '../../shared/ui/toast/toast';
import { PasswordForm } from '../me/password-form';
import { AuthLayout } from './auth-layout';

/**
 * Where a user with a temporary password lands after sign-in (D17): the API refuses everything else
 * (`PasswordChangeRequiredFilter`) until they choose their own password. Then the app opens.
 */
@Component({
  selector: 'sr-change-password-page',
  imports: [AuthLayout, Button, PasswordForm],
  template: `
    <sr-auth-layout plain>
      <p authHero i18n="@@changePassword.hero">كلمة المرور المؤقتة بتشتغل مرة واحدة. بعد ما تغيّرها محدش غيرك هيعرف الجديدة.</p>

      <button authTop srButton type="button" class="out" size="sm" variant="ghost" [loading]="leaving()" (click)="logout()" i18n="@@changePassword.logout">تسجيل الخروج</button>

      <div class="heading">
        <h1 i18n="@@changePassword.title">لازم تغيّر كلمة المرور الأول</h1>
        <p i18n="@@changePassword.text">إنت داخل بكلمة مرور مؤقتة. اختار كلمة مرور جديدة علشان تكمّل.</p>
      </div>

      <sr-password-form lg [currentLabel]="temporaryLabel" (changed)="open()" />
    </sr-auth-layout>
  `,
  styleUrl: './auth-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChangePasswordPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  protected readonly leaving = signal(false);
  protected readonly temporaryLabel = $localize`:@@changePassword.temporary:كلمة المرور المؤقتة`;

  protected open(): void {
    this.toast.success($localize`:@@password.changed:كلمة المرور اتغيرت.`);
    void this.router.navigateByUrl('/');
  }

  protected logout(): void {
    this.leaving.set(true);
    this.auth.logout().subscribe();
  }
}
