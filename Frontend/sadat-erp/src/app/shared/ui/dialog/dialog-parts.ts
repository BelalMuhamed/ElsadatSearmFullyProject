import { DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';

/**
 * Top of a drawer or modal: the title (it names the dialog for screen readers), an optional
 * line under it (projected) and the close ×.
 */
@Component({
  selector: 'sr-dialog-header',
  template: `
    <div class="titles">
      <h2 class="h2" [id]="titleId">{{ heading() }}</h2>
      <ng-content />
    </div>
    @if (leave() || !ref.disableClose) {
      <button type="button" class="close" i18n-aria-label="@@dialog.close" aria-label="اقفل" (click)="close()">
        <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18" /></svg>
      </button>
    }
  `,
  styles: `
    :host {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 12px;
      padding: 20px 24px;
      border-block-end: 1px solid var(--sr-surface-border);
    }
    :host-context(.sr-modal-panel) {
      padding: 24px 24px 0;
      border: 0;
    }
    .titles {
      display: flex;
      flex-direction: column;
      gap: 4px;
      min-inline-size: 0;
      color: var(--sr-text-dim);
      font-size: 13px;
    }
    .h2 {
      color: var(--sr-text);
      font-size: 17px;
    }
    .close {
      display: inline-grid;
      place-items: center;
      flex: 0 0 auto;
      inline-size: 36px;
      block-size: 36px;
      border-radius: 10px;
      border: 1px solid var(--sr-control-border);
      background: transparent;
      color: var(--sr-text-dim);
      cursor: pointer;
    }
    .close:hover {
      border-color: var(--sr-control-border-hover);
      color: var(--sr-text);
    }
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 2;
      stroke-linecap: round;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DialogHeader {
  readonly heading = input.required<string>();
  /** What × does instead of closing at once: a form with unsaved input asks first (`dismissible: false`). */
  readonly leave = input<(() => void) | null>(null);

  protected readonly ref = inject(DialogRef);
  protected readonly titleId = this.ref.config.ariaLabelledBy ?? '';

  protected close(): void {
    const leave = this.leave();
    if (leave) {
      leave();
    } else {
      this.ref.close();
    }
  }
}

/** The scrolling middle of a drawer or modal. */
@Component({
  selector: 'sr-dialog-body',
  template: '<ng-content />',
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 16px;
      flex: 1;
      min-block-size: 0;
      overflow-y: auto;
      padding: 20px 24px;
    }
    :host-context(.sr-modal-panel) {
      gap: 14px;
      padding: 14px 24px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DialogBody {}

/**
 * The actions row at the bottom. In a drawer the main action comes first (start side, as in
 * Products.dc.html); in a modal the row sits on the end side (Users.dc.html: «رجوع» then the action).
 */
@Component({
  selector: 'sr-dialog-footer',
  template: '<ng-content />',
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 10px;
      padding: 16px 24px;
      border-block-start: 1px solid var(--sr-surface-border);
    }
    :host-context(.sr-modal-panel) {
      justify-content: flex-end;
      padding: 0 24px 24px;
      border: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DialogFooter {}
