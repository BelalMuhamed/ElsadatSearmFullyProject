import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Button } from '../button/button';
import { Field, InputControl } from '../field/field';
import { DialogBody, DialogFooter, DialogHeader } from './dialog-parts';
import { ModalService } from './dialog.service';

/** What the confirm modal says. */
export interface ConfirmOptions {
  /** The question, e.g. «توقف حساب يوسف هاني؟». */
  title: string;
  /** What will happen, in words (README §2.4 rule 4: the consequence before the confirm). */
  message?: string;
  /** Each effect on its own line, e.g. «٣٢ قطعة تخرج من مخزن السادات». */
  consequences?: readonly string[];
  /** The action button, e.g. «أوقف الحساب». */
  confirmLabel: string;
  /** Default «رجوع». */
  cancelLabel?: string;
  /** Red action for destructive or irreversible steps. */
  danger?: boolean;
}

/** A confirm that also asks why (a rejection or a suspension needs a reason). */
export interface ConfirmReasonOptions extends ConfirmOptions {
  /** Default «السبب». */
  reasonLabel?: string;
  reasonHint?: string;
  /** The longest reason the server takes. */
  reasonMaxLength?: number;
}

interface ConfirmData extends ConfirmReasonOptions {
  askReason: boolean;
}

/** The answer: `reason` is only filled when it was asked for. */
interface ConfirmAnswer {
  reason: string;
}

@Component({
  selector: 'sr-confirm-modal',
  imports: [Button, DialogHeader, DialogBody, DialogFooter, Field, InputControl],
  template: `
    <sr-dialog-header [heading]="data.title" />
    @if (data.message || data.consequences?.length || data.askReason) {
      <sr-dialog-body>
        @if (data.message) {
          <p class="message">{{ data.message }}</p>
        }
        @if (data.consequences?.length) {
          <ul class="consequences">
            @for (line of data.consequences; track $index) {
              <li>{{ line }}</li>
            }
          </ul>
        }
        @if (data.askReason) {
          <sr-field [label]="reasonLabel" required [hint]="data.reasonHint ?? ''" [error]="reasonError()">
            <textarea srInput cdkFocusInitial rows="3" [attr.maxlength]="data.reasonMaxLength ?? null" [value]="reason()" (input)="onReason($event)"></textarea>
          </sr-field>
        }
      </sr-dialog-body>
    }
    <sr-dialog-footer>
      <button srButton type="button" [attr.cdkFocusInitial]="data.askReason ? null : ''" (click)="ref.close()">
        {{ data.cancelLabel || cancelLabel }}
      </button>
      <button srButton type="button" [variant]="data.danger ? 'danger' : 'primary'" (click)="confirm()">
        {{ data.confirmLabel }}
      </button>
    </sr-dialog-footer>
  `,
  styles: `
    .message {
      margin: 0;
      color: var(--sr-text-soft);
      line-height: 1.8;
    }
    .consequences {
      margin: 0;
      padding-inline-start: 20px;
      color: var(--sr-text-soft);
      line-height: 1.9;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ConfirmModal {
  protected readonly data = inject<ConfirmData>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<ConfirmAnswer>>(DialogRef);

  protected readonly cancelLabel = $localize`:@@confirm.cancel:رجوع`;
  protected readonly reasonLabel = this.data.reasonLabel || $localize`:@@confirm.reason:السبب`;
  private readonly reasonRequired = $localize`:@@confirm.reasonRequired:اكتب السبب الأول`;

  protected readonly reason = signal('');
  private readonly tried = signal(false);
  protected readonly reasonError = computed(() => (this.tried() && !this.reason().trim() ? this.reasonRequired : ''));

  protected onReason(event: Event): void {
    this.reason.set((event.target as HTMLTextAreaElement).value);
  }

  protected confirm(): void {
    if (this.data.askReason && !this.reason().trim()) {
      this.tried.set(true);
      return;
    }
    this.ref.close({ reason: this.reason().trim() });
  }
}

/**
 * «Are you sure?» in one line (D53): a modal with the consequence, «رجوع» focused first so Enter
 * doesn't run a destructive action by accident.
 *
 * ```ts
 * if (await this.confirm.ask({ title: 'إلغاء الفاتورة؟', consequences: [...], confirmLabel: 'اطلب إلغاء', danger: true })) { … }
 * const reason = await this.confirm.askReason({ title: 'توقف حساب يوسف هاني؟', confirmLabel: 'أوقف الحساب', danger: true });
 * ```
 */
@Injectable({ providedIn: 'root' })
export class ConfirmService {
  private readonly modal = inject(ModalService);

  /** true when the user confirmed. */
  async ask(options: ConfirmOptions): Promise<boolean> {
    return !!(await this.open({ ...options, askReason: false }));
  }

  /** The written reason when the user confirmed, null when they backed out. */
  async askReason(options: ConfirmReasonOptions): Promise<string | null> {
    return (await this.open({ ...options, askReason: true }))?.reason ?? null;
  }

  private open(data: ConfirmData): Promise<ConfirmAnswer | undefined> {
    return firstValueFrom(this.modal.open<ConfirmAnswer, ConfirmData>(ConfirmModal, { data }).closed);
  }
}
