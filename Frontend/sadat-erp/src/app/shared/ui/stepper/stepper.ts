import { ChangeDetectionStrategy, Component, inject, input, numberAttribute } from '@angular/core';
import { LanguageService } from '../../../core/i18n/language.service';
import { formatNumber } from '../../pipes/format.pipes';

/**
 * Where the user is in a short flow (screen 74 «١ رفع ← ٢ مراجعة ← ٣ تأكيد»): done steps get a
 * green ✓, the current one is gold and bold, the rest are dim. Not clickable; screen readers hear
 * «الخطوة ٢ من ٣» on the current one.
 *
 * ```html
 * <sr-stepper [steps]="['رفع', 'مراجعة', 'تأكيد']" [current]="2" />
 * ```
 */
@Component({
  selector: 'sr-stepper',
  template: `
    <ol>
      @for (step of steps(); track $index; let i = $index) {
        <li [class.done]="i + 1 < current()" [class.now]="i + 1 === current()" [attr.aria-current]="i + 1 === current() ? 'step' : null">
          <span class="dot" aria-hidden="true">
            @if (i + 1 < current()) {
              <svg width="12" height="12" viewBox="0 0 24 24"><path d="M20 6 9 17l-5-5" /></svg>
            } @else {
              {{ digit(i + 1) }}
            }
          </span>
          <span class="label">{{ step }}</span>
          @if (i + 1 < current()) {
            <span class="sr-only" i18n="@@stepper.done">(خلصت)</span>
          }
        </li>
      }
    </ol>
  `,
  styles: `
    ol {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 8px;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      color: var(--sr-text-muted);
      font-size: 13px;
    }
    li + li::before {
      content: '';
      inline-size: 28px;
      block-size: 1px;
      margin-inline-end: 2px;
      background: var(--sr-line-strong);
    }
    .dot {
      display: inline-grid;
      place-items: center;
      inline-size: 22px;
      block-size: 22px;
      border-radius: 50%;
      border: 1px solid var(--sr-line-strong);
      font-size: 11.5px;
      font-weight: 700;
    }
    .done {
      color: var(--sr-ok);
    }
    .done .dot {
      border-color: var(--sr-ok-border);
      background: var(--sr-ok-bg);
    }
    .now {
      color: var(--sr-text);
      font-weight: 700;
    }
    .now .dot {
      border: 0;
      background: var(--sr-gold-grad);
      color: var(--sr-gold-ink);
    }
    svg {
      fill: none;
      stroke: currentColor;
      stroke-width: 3;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Stepper {
  private readonly language = inject(LanguageService);

  /** The steps' names, in order. */
  readonly steps = input.required<readonly string[]>();
  /** The current step, from 1. */
  readonly current = input(1, { transform: numberAttribute });

  protected digit(value: number): string {
    return formatNumber(this.language.intlLocale(), value, 0);
  }
}
