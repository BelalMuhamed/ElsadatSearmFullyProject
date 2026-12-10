import { Injectable, inject } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { ApiError } from '../../core/api/api.models';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmService } from '../../shared/ui/dialog/confirm';
import { ModalService } from '../../shared/ui/dialog/dialog.service';
import { ToastService } from '../../shared/ui/toast/toast';
import { TemporaryPasswordData, TemporaryPasswordModal } from './temporary-password';
import { UserRef } from './users.models';
import { UsersService } from './users.service';

/** The longest suspension reason the server takes. */
const reasonMaxLength = 500;

/**
 * What an administrator does to an account (screens 10 and 11): each action asks first, saying what
 * will happen, then runs and reports. The promise says whether it was done.
 */
@Injectable({ providedIn: 'root' })
export class UserActions {
  private readonly users = inject(UsersService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly modal = inject(ModalService);
  private readonly toast = inject(ToastService);

  /** Suspends the account, with a written reason. */
  async suspend(user: UserRef): Promise<boolean> {
    const reason = await this.confirm.askReason({
      title: $localize`:@@users.suspendTitle:توقف حساب ${user.fullName}:name:؟`,
      message: $localize`:@@users.suspendText:هيطلع من كل الأجهزة فورًا ومش هيقدر يدخل لحد ما ترجّع الحساب. البيانات اللي عملها هتفضل زي ما هي.`,
      reasonHint: $localize`:@@users.suspendHint:بيتسجل في سجل التغييرات`,
      reasonMaxLength,
      confirmLabel: $localize`:@@users.suspend:أوقف الحساب`,
      danger: true,
    });
    return reason !== null && this.done(this.users.suspend(user.id, reason), $localize`:@@users.suspended:حساب ${user.fullName}:name: اتوقف.`);
  }

  /** Lets a suspended account sign in again. */
  async reactivate(user: UserRef): Promise<boolean> {
    const sure = await this.confirm.ask({
      title: $localize`:@@users.reactivateTitle:ترجّع حساب ${user.fullName}:name:؟`,
      message: $localize`:@@users.reactivateText:هيقدر يدخل تاني بنفس كلمة المرور وبنفس صلاحياته.`,
      confirmLabel: $localize`:@@users.reactivate:رجّع الحساب`,
    });
    return sure && this.done(this.users.reactivate(user.id), $localize`:@@users.reactivated:حساب ${user.fullName}:name: رجع.`);
  }

  /** Signs the user out of every device. */
  async signOutEverywhere(user: UserRef): Promise<boolean> {
    const sure = await this.confirm.ask({
      title: $localize`:@@users.signOutTitle:تخرّج ${user.fullName}:name: من كل الأجهزة؟`,
      message: $localize`:@@users.signOutText:هيحتاج يدخل تاني بكلمة المرور بتاعته. الحساب نفسه مش هيقف.`,
      confirmLabel: $localize`:@@users.signOut:خروج من كل الأجهزة`,
    });
    if (!sure || !(await this.done(this.users.revokeSessions(user.id), $localize`:@@users.signedOut:${user.fullName}:name: خرج من كل الأجهزة.`))) {
      return false;
    }
    if (user.id === this.auth.user()?.id) {
      this.auth.sessionExpired();
    }
    return true;
  }

  /** Makes a temporary password; null when the administrator backed out or it failed. */
  async makeTemporaryPassword(user: UserRef): Promise<string | null> {
    const sure = await this.confirm.ask({
      title: $localize`:@@users.tempTitle:تعمل كلمة مرور مؤقتة لـ ${user.fullName}:name:؟`,
      message: $localize`:@@users.tempText:كلمة المرور الحالية مش هتشتغل تاني، وهيطلع من كل الأجهزة.`,
      confirmLabel: $localize`:@@users.tempMake:اعمل كلمة مرور مؤقتة`,
    });
    if (!sure) {
      return null;
    }
    try {
      return await firstValueFrom(this.users.temporaryPassword(user.id));
    } catch (error: unknown) {
      this.failed(error);
      return null;
    }
  }

  /** Makes a temporary password and shows it in a modal (the users list); resolves when it is closed. */
  async showTemporaryPassword(user: UserRef): Promise<boolean> {
    const password = await this.makeTemporaryPassword(user);
    if (password === null) {
      return false;
    }
    const data: TemporaryPasswordData = { fullName: user.fullName, password };
    await firstValueFrom(this.modal.open(TemporaryPasswordModal, { data, dismissible: false }).closed);
    return true;
  }

  /** Runs the call and says it is done, or why it failed. */
  private async done(call: Observable<unknown>, text: string): Promise<boolean> {
    try {
      await firstValueFrom(call);
      this.toast.success(text);
      return true;
    } catch (error: unknown) {
      this.failed(error);
      return false;
    }
  }

  private failed(error: unknown): void {
    if (!(error instanceof ApiError)) {
      throw error;
    }
    this.toast.error(error.message);
  }
}
