import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { ChangeDetectionStrategy, Component, booleanAttribute, input, output } from '@angular/core';
import { Button, ButtonVariant } from '../button/button';

/** One action of a menu. */
export interface MenuItem<T extends string = string> {
  readonly id: T;
  readonly label: string;
  /** Red: an action that takes something away. */
  readonly danger?: boolean;
  /** Why it can't be done now (rule 5); shown under the label. Empty = it can. */
  readonly disabledReason?: string;
}

/**
 * A button that opens a list of actions: the «⋯» at the end of a table row (`compact`), or a
 * labelled button («+ مستخدم جديد»). Arrow keys, Enter and Esc work; a locked action stays in the
 * list with its reason.
 *
 * ```html
 * <sr-menu-button compact [label]="'إجراءات تانية لـ ' + row.name" [items]="actionsOf(row)" (picked)="run($event, row)" />
 * ```
 */
@Component({
  selector: 'sr-menu-button',
  imports: [Button, CdkMenu, CdkMenuItem, CdkMenuTrigger],
  template: `
    @if (compact()) {
      <button type="button" class="dots" [attr.aria-label]="label()" [cdkMenuTriggerFor]="menu">
        <span aria-hidden="true">⋯</span>
      </button>
    } @else {
      <button srButton type="button" [variant]="variant()" [cdkMenuTriggerFor]="menu">{{ label() }}</button>
    }
    <ng-template #menu>
      <div class="sr-menu" cdkMenu>
        @for (item of items(); track item.id) {
          <button
            type="button"
            cdkMenuItem
            [class.danger]="item.danger"
            [cdkMenuItemDisabled]="!!item.disabledReason"
            (cdkMenuItemTriggered)="picked.emit(item.id)"
          >
            <span class="text">
              {{ item.label }}
              @if (item.disabledReason) {
                <small>{{ item.disabledReason }}</small>
              }
            </span>
          </button>
        }
      </div>
    </ng-template>
  `,
  styles: `
    :host {
      display: inline-flex;
    }
    .dots {
      display: inline-grid;
      place-items: center;
      inline-size: 34px;
      block-size: 34px;
      border-radius: 10px;
      border: 1px solid var(--sr-control-border);
      background: transparent;
      color: var(--sr-text-dim);
      font-size: 16px;
      line-height: 1;
      cursor: pointer;
    }
    .dots:hover,
    .dots[aria-expanded='true'] {
      border-color: var(--sr-control-border-hover);
      color: var(--sr-text);
    }
    .text {
      display: flex;
      flex-direction: column;
      gap: 2px;
      max-inline-size: 260px;
    }
    small {
      color: var(--sr-text-muted);
      font-size: 11.5px;
      font-weight: 500;
      line-height: 1.5;
    }
    .danger {
      color: var(--sr-bad);
    }
    [aria-disabled='true'] {
      color: var(--sr-text-faint);
      cursor: not-allowed;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MenuButton<T extends string = string> {
  /** The button's text; with `compact`, its name for screen readers. */
  readonly label = input.required<string>();
  readonly items = input.required<readonly MenuItem<T>[]>();
  /** Shows «⋯» instead of the label. */
  readonly compact = input(false, { transform: booleanAttribute });
  readonly variant = input<ButtonVariant>('secondary');

  /** The action the user picked. */
  readonly picked = output<T>();
}
