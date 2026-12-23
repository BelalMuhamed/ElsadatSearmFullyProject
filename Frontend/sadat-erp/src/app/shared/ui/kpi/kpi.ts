import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, booleanAttribute, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

/**
 * A key number (`.kpi`): label, the value (projected, already formatted with the `sr*` pipes),
 * and a small line under it. With `link` the whole card opens that page. Put several inside a
 * `.sr-kpis` row.
 *
 * With `pressed` set (true or false) the card is a button that filters the list under it (screen 22):
 * it stands out while its filter is on, `picked` says it was clicked, and `tone` colours its label and number.
 *
 * ```html
 * <sr-kpi label="مبيعات الشهر" sub="١٤٢ فاتورة مؤكدة" link="/sales/invoices">{{ total() | srMoney }}</sr-kpi>
 * ```
 */
@Component({
  selector: 'sr-kpi',
  imports: [RouterLink, NgTemplateOutlet],
  template: `
    <ng-template #body>
      <span class="label">{{ label() }}</span>
      <b class="value"><ng-content /></b>
      @if (sub()) {
        <small>{{ sub() }}</small>
      }
    </ng-template>
    @if (link()) {
      <a class="box" [routerLink]="link()"><ng-container [ngTemplateOutlet]="body" /></a>
    } @else if (pressed() !== undefined) {
      <button type="button" class="box" [attr.aria-pressed]="pressed()" (click)="picked.emit()"><ng-container [ngTemplateOutlet]="body" /></button>
    } @else {
      <div class="box"><ng-container [ngTemplateOutlet]="body" /></div>
    }
  `,
  styles: `
    :host {
      display: block;
      min-inline-size: 0;
    }
    .box {
      display: flex;
      flex-direction: column;
      gap: 3px;
      block-size: 100%;
      padding: 14px 16px;
      border-radius: 16px;
      border: 1px solid var(--sr-surface-border);
      background: var(--sr-surface);
      box-shadow: var(--sr-surface-shadow);
      color: inherit;
      text-decoration: none;
    }
    button.box {
      inline-size: 100%;
      font: inherit;
      text-align: start;
      cursor: pointer;
    }
    a.box:hover,
    button.box:hover {
      border-color: var(--sr-line-strong);
    }
    :host(.gold) .box {
      border-color: var(--sr-kpi-gold-border);
      background: var(--sr-kpi-gold-bg);
    }
    .label {
      font-size: var(--sr-fs-sm);
      font-weight: 600;
      color: var(--sr-text-dim);
    }
    .value {
      font-size: 21px;
      line-height: 1.35;
      font-variant-numeric: tabular-nums;
    }
    small {
      font-size: var(--sr-fs-sm);
      color: var(--sr-text-muted);
    }
    /* A count that is good or bad news (screen 74: «سليم وجاهز» / «فيهم أخطاء»). */
    :host(.ok) .box {
      border-color: var(--sr-ok-border);
    }
    :host(.ok) .value {
      color: var(--sr-ok);
    }
    :host(.bad) .box {
      border-color: var(--sr-bad-border);
    }
    :host(.bad) .value {
      color: var(--sr-bad);
    }
    /* A filter: the tone names the status, the edge says it is on. */
    :host(.filter) .box {
      border-color: var(--sr-surface-border);
    }
    :host(.filter) .box[aria-pressed='true'] {
      border-color: var(--sr-gold-border);
      background: var(--sr-gold-bg);
    }
    :host(.filter.ok) .label {
      color: var(--sr-ok);
    }
    :host(.filter.warn) .label,
    :host(.filter.warn) .value {
      color: var(--sr-warn);
    }
    :host(.filter.bad) .label {
      color: var(--sr-bad);
    }
  `,
  host: { '[class.gold]': 'gold()', '[class.ok]': "tone() === 'ok'", '[class.bad]': "tone() === 'bad'", '[class.warn]': "tone() === 'warn'", '[class.filter]': 'pressed() !== undefined' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Kpi {
  readonly label = input.required<string>();
  /** The small line under the value. */
  readonly sub = input('');
  /** Route opened when the card is clicked; empty = not a link. */
  readonly link = input('');
  /** The highlighted (gold) KPI. */
  readonly gold = input(false, { transform: booleanAttribute });
  /** Colours the value and the edge: `ok` good news, `bad` a problem; '' neutral. `warn` shows on a filter card only. */
  readonly tone = input<'ok' | 'warn' | 'bad' | ''>('');
  /** Set = the card is a filter button, on or off. */
  readonly pressed = input<boolean>();
  /** The filter card was clicked. */
  readonly picked = output<void>();
}
