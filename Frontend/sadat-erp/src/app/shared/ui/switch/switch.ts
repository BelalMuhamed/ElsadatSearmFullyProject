import { ChangeDetectionStrategy, Component, booleanAttribute, input, model } from '@angular/core';

/**
 * An on/off toggle (`.switch`) with its text, e.g. a notification type in the user's settings.
 * `locked` shows a setting that can't be changed (approval requests can't be turned off, D44).
 *
 * ```html
 * <sr-switch [(checked)]="invoiceAlerts">الفواتير المستنية تأكيد</sr-switch>
 * ```
 */
@Component({
  selector: 'sr-switch',
  template: `
    <button
      type="button"
      role="switch"
      [attr.aria-checked]="checked()"
      [attr.aria-disabled]="locked() ? 'true' : null"
      [attr.aria-label]="ariaLabel() || null"
      (click)="toggle()"
    >
      <span class="track" aria-hidden="true"></span>
      <span class="text"><ng-content /></span>
    </button>
  `,
  styles: `
    :host {
      display: inline-flex;
    }
    button {
      display: inline-flex;
      align-items: center;
      gap: 10px;
      padding: 0;
      border: 0;
      background: transparent;
      color: var(--sr-text-soft);
      font-size: var(--sr-fs-body);
      text-align: start;
      cursor: pointer;
    }
    button[aria-disabled='true'] {
      cursor: not-allowed;
    }
    .track {
      position: relative;
      flex: 0 0 40px;
      block-size: 22px;
      border-radius: var(--sr-radius-chip);
      background: var(--sr-switch-off);
      transition: background 0.15s;
    }
    .track::after {
      content: '';
      position: absolute;
      inset-block-start: 3px;
      inset-inline-start: 3px;
      inline-size: 16px;
      block-size: 16px;
      border-radius: 50%;
      background: var(--sr-switch-off-knob);
      box-shadow: 0 1px 2px rgba(0, 0, 0, 0.2);
      transition: inset-inline-start 0.15s;
    }
    button[aria-checked='true'] .track {
      background: var(--sr-switch-on);
    }
    button[aria-checked='true'] .track::after {
      inset-inline-start: 21px;
      background: var(--sr-switch-on-knob);
    }
    button[aria-disabled='true'] .track {
      background: var(--sr-switch-lock);
    }
    .text:empty {
      display: none;
    }
    @media (prefers-reduced-motion: reduce) {
      .track,
      .track::after {
        transition: none;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Switch {
  readonly checked = model(false);
  /** Shown but can't be changed. */
  readonly locked = input(false, { transform: booleanAttribute });
  /** Name for a switch without visible text (e.g. inside a table row). */
  readonly ariaLabel = input('');

  protected toggle(): void {
    if (!this.locked()) this.checked.update((on) => !on);
  }
}
