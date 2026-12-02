import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';

/**
 * Where a user who must change the initial password (D17) lands until M1 builds the real
 * change-password screen. The API refuses everything else for this user (`PasswordChangeRequiredFilter`),
 * so the page explains the next step and offers sign-out.
 */
@Component({
  selector: 'sr-change-password-page',
  template: `
    <main class="box">
      <img src="logo.svg" alt="" width="48" height="36" />
      <h1 i18n="@@changePassword.title">لازم تغيّر كلمة المرور الأول</h1>
      <p i18n="@@changePassword.text">
        دي كلمة مرور مؤقتة. شاشة تغيير كلمة المرور لسه بتتبني، فكلّم مسؤول النظام في شركتك يغيّرها معاك.
      </p>
      <button type="button" class="out" [disabled]="leaving()" (click)="logout()" i18n="@@changePassword.logout">
        تسجيل الخروج
      </button>
    </main>
  `,
  styles: `
    :host {
      display: grid;
      place-items: center;
      min-block-size: 100dvh;
      padding: 20px;
      box-sizing: border-box;
      background: var(--sr-bg-image), var(--sr-bg);
    }
    .box {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 14px;
      max-inline-size: 440px;
      padding: 36px 32px;
      border-radius: var(--sr-radius-card);
      background: var(--sr-pop);
      border: 1px solid var(--sr-pop-border);
      text-align: center;
    }
    h1 {
      margin: 0;
      font-size: var(--sr-fs-h1);
    }
    p {
      margin: 0;
      line-height: 1.8;
      color: var(--sr-text-dim);
    }
    .out {
      block-size: 44px;
      padding-inline: 24px;
      border-radius: var(--sr-radius-control);
      border: 1px solid var(--sr-control-border);
      background: var(--sr-control-bg);
      color: var(--sr-text);
      font: 600 14px var(--sr-font);
      cursor: pointer;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChangePasswordPage {
  private readonly auth = inject(AuthService);
  protected readonly leaving = signal(false);

  protected logout(): void {
    this.leaving.set(true);
    this.auth.logout().subscribe();
  }
}
