import { Clipboard } from '@angular/cdk/clipboard';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { Button } from '../../shared/ui/button/button';
import { DialogBody, DialogFooter, DialogHeader } from '../../shared/ui/dialog/dialog-parts';
import { Note } from '../../shared/ui/note/note';

/** A temporary password just made, with «انسخ» (screen 11). It is never shown again (D66). */
@Component({
  selector: 'sr-temporary-password',
  imports: [Button, Note],
  template: `
    <sr-note tone="warn" role="status">
      <span class="box">
        <span i18n="@@tempPassword.once">كلمة المرور المؤقتة — بتظهر مرة واحدة بس</span>
        <span class="line">
          <code class="mono">{{ password() }}</code>
          <button srButton size="sm" type="button" (click)="copy()">
            @if (copied()) {
              <ng-container i18n="@@tempPassword.copied">اتنسخت</ng-container>
            } @else {
              <ng-container i18n="@@tempPassword.copy">انسخ</ng-container>
            }
          </button>
        </span>
        <span i18n="@@tempPassword.mustChange">أول ما يدخل بيها هيتطلب منه يغيّرها.</span>
      </span>
    </sr-note>
  `,
  styles: `
    .box {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }
    .line {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px;
    }
    code {
      flex: 1;
      padding: 10px 12px;
      border-radius: 10px;
      border: 1px solid var(--sr-control-border);
      background: var(--sr-control-bg);
      color: var(--sr-text);
      font-size: 16px;
      font-weight: 600;
      letter-spacing: 1px;
      white-space: nowrap;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemporaryPassword {
  private readonly clipboard = inject(Clipboard);

  readonly password = input.required<string>();

  protected readonly copied = signal(false);

  protected copy(): void {
    this.copied.set(this.clipboard.copy(this.password()));
  }
}

/** What the modal shows. */
export interface TemporaryPasswordData {
  readonly fullName: string;
  readonly password: string;
}

/** The temporary password in a modal that only its button closes, so a stray click can't lose it. */
@Component({
  selector: 'sr-temporary-password-modal',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, TemporaryPassword],
  template: `
    <sr-dialog-header [heading]="heading" />
    <sr-dialog-body>
      <p class="sub" i18n="@@tempPassword.send">انسخها وابعتهاله بنفسك قبل ما تقفل.</p>
      <sr-temporary-password [password]="data.password" />
    </sr-dialog-body>
    <sr-dialog-footer>
      <button srButton variant="primary" type="button" (click)="ref.close()" i18n="@@tempPassword.done">تمام، نسختها</button>
    </sr-dialog-footer>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemporaryPasswordModal {
  protected readonly data = inject<TemporaryPasswordData>(DIALOG_DATA);
  protected readonly ref = inject(DialogRef);
  protected readonly heading = $localize`:@@tempPassword.title:كلمة مرور ${this.data.fullName}:name:`;
}
