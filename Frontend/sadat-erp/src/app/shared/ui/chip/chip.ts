import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Tone } from '../tones';

/**
 * A status badge (`.chip` + `.c-*`). The colour carries the meaning everywhere in the system:
 * pending is always `warn` (orange), points and coupons always `pts` (teal).
 *
 * ```html
 * <sr-chip tone="warn">طلب إلغاء</sr-chip>
 * ```
 */
@Component({
  selector: 'sr-chip',
  template: '<ng-content />',
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      block-size: 24px;
      padding: 0 10px;
      border-radius: var(--sr-radius-chip);
      border: 1px solid var(--sr-neu-border);
      background: var(--sr-neu-bg);
      color: var(--sr-neu);
      font-size: 12px;
      font-weight: 600;
      white-space: nowrap;
    }
    :host(.ok) { border-color: var(--sr-ok-border); background: var(--sr-ok-bg); color: var(--sr-ok); }
    :host(.warn) { border-color: var(--sr-warn-border); background: var(--sr-warn-bg); color: var(--sr-warn); }
    :host(.bad) { border-color: var(--sr-bad-border); background: var(--sr-bad-bg); color: var(--sr-bad); }
    :host(.info) { border-color: var(--sr-info-border); background: var(--sr-info-bg); color: var(--sr-info); }
    :host(.pts) { border-color: var(--sr-pts-border); background: var(--sr-pts-bg); color: var(--sr-pts); }
    :host(.gold) { border-color: var(--sr-gold-border); background: var(--sr-gold-bg); color: var(--sr-gold); }
  `,
  host: { '[class]': 'tone()' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Chip {
  readonly tone = input<Tone>('neu');
}
